using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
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
        IFileStore store,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var employee = await db.RequireAsync<Employee>(user.EmployeeId, ct);
        var removed = await PictureFiles.RemoveAsync(db, employee.Id, ct);
        if (removed.Count == 0 && !db.ChangeTracker.HasChanges())
        {
            return TypedResults.NoContent();
        }

        activity.Record(
            ActivityAction.Updated,
            employee,
            new ActivityDetails([new FieldChange("picture", null, null, Sensitive: true)])
        );
        await db.SaveChangesAsync(ct);
        await PictureFiles.DeleteBytesAsync(store, removed, ct);
        return TypedResults.NoContent();
    }
}
