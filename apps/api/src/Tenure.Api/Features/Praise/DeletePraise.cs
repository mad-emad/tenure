using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Praise;

/// <summary>
/// <c>DELETE /api/v1/praise/{id}</c>: remove a praise. Only the giver or any Admin may remove it;
/// the recipient cannot (PRS-04).
/// </summary>
public static class DeletePraise
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/{id:guid}", Handle)
            .WithName(nameof(DeletePraise))
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<NoContent> Handle(
        Guid id,
        AppDbContext db,
        Access access,
        CurrentUser user,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var praise = await db.RequireAsync<Domain.Praise>(id, ct);
        if (!PraiseRules.CanDelete(praise.GiverId, user.EmployeeId, access.IsAdmin))
        {
            throw new DomainException(CommonErrors.Forbidden);
        }

        var recipientName = await db.Set<Employee>()
            .Where(e => e.Id == praise.RecipientId)
            .Select(e => e.Name)
            .SingleAsync(ct);
        db.Remove(praise);
        activity.Record(
            ActivityAction.Deleted,
            praise,
            label: PraiseRules.ActivityLabel(praise.Badge, recipientName)
        );
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
