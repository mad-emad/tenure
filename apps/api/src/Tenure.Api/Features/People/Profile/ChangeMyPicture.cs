using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Features.People.Employees;

namespace Tenure.Api.Features.People.Profile;

/// <summary>
/// <c>PUT /api/v1/me/profile/picture</c>: a person sets their own picture (PPL-02, PPL-03) from an
/// uploaded image, or in a demo organization from a built-in sample (DEMO-43). The previous
/// picture is removed.
/// </summary>
public static class ChangeMyPicture
{
    public const int SampleKeyMaxLength = 100;

    public sealed record Response(string PictureUrl);

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("/picture", Handle)
            .WithName(nameof(ChangeMyPicture))
            .AcceptsUpload()
            .DisableAntiforgery()
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<Response>> Handle(
        IFormFile? file,
        [FromForm, StringLength(SampleKeyMaxLength)] string? sampleKey,
        AppDbContext db,
        CurrentUser user,
        FileUploads uploads,
        IFileStore store,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var employee = await db.RequireAsync<Employee>(user.EmployeeId, ct);
        var previous = await PictureFiles.RemoveAsync(db, employee.Id, ct);
        var stored = await uploads.AttachAsync(
            file,
            TextInput.Clean(sampleKey),
            FileOwnerKind.EmployeePicture,
            employee.Id,
            FilePurpose.Picture,
            "file",
            ct
        );
        activity.Record(
            ActivityAction.Updated,
            employee,
            new ActivityDetails([new FieldChange("picture", null, null, Sensitive: true)])
        );
        await db.SaveChangesAsync(ct);

        await PictureFiles.DeleteBytesAsync(store, previous, ct);
        return TypedResults.Ok(new Response(EmployeeRows.FileUrl(stored.Id)));
    }
}
