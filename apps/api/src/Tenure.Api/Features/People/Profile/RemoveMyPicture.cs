using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.People.Profile;

/// <summary><c>DELETE /api/v1/me/profile/picture</c>: a person removes their own picture (PPL-03).</summary>
public static class RemoveMyPicture
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/picture", Handle)
            .WithName(nameof(RemoveMyPicture))
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<NoContent> Handle(
        AppDbContext db,
        CurrentUser user,
        FileUploads uploads,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var employee = await db.RequireAsync<Employee>(user.EmployeeId, ct);
        var hasPicture = await db.Set<StoredFile>()
            .AnyAsync(
                f => f.OwnerKind == FileOwnerKind.EmployeePicture && f.OwnerId == employee.Id,
                ct
            );
        if (!hasPicture)
        {
            return TypedResults.NoContent();
        }

        await uploads.DeleteForOwnerAsync(FileOwnerKind.EmployeePicture, employee.Id, ct);

        activity.Record(
            ActivityAction.Updated,
            employee,
            new ActivityDetails([new FieldChange("picture", null, null, Sensitive: true)])
        );
        await uploads.SaveAsync(ct);
        return TypedResults.NoContent();
    }
}
