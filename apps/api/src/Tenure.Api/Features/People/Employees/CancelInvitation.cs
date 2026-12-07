using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.People.Employees;

/// <summary>
/// <c>POST /api/v1/employees/{id}/cancel-invitation</c>: removes an Invited person who has no
/// history, with their invitations, shift assignments, pay structure, picture and the record
/// comments about them (PPL-43, PPL-48, PPL-74). Otherwise 409 <c>people.has_history</c>.
/// </summary>
public static class CancelInvitation
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/cancel-invitation", Handle)
            .WithName(nameof(CancelInvitation))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<NoContent> Handle(
        Guid id,
        AppDbContext db,
        Access access,
        PeopleGuards guards,
        FileUploads uploads,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        access.EnsureNotSelf(id);
        var person = await guards.LoadAsync(id, ct);
        PeopleGuards.EnsureState(person, LifecycleState.Invited);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await guards.LockAsync(ct);
        if (await PersonHistory.ExistsAsync(db, id, ct))
        {
            throw new DomainException(PeopleErrors.HasHistory);
        }

        var comments = await db.Set<Comment>().Where(c => c.EmployeeId == id).ToListAsync(ct);
        var commentIds = comments.Select(c => c.Id).ToList();
        db.RemoveRange(
            await db.Set<CommentMention>()
                .Where(m => commentIds.Contains(m.CommentId) || m.EmployeeId == id)
                .ToListAsync(ct)
        );
        db.RemoveRange(comments);
        db.RemoveRange(await db.Set<AccountToken>().Where(t => t.AccountId == id).ToListAsync(ct));
        db.RemoveRange(
            await db.Set<ShiftAssignment>().Where(s => s.EmployeeId == id).ToListAsync(ct)
        );
        db.RemoveRange(
            await db.Set<PayStructureComponent>().Where(p => p.EmployeeId == id).ToListAsync(ct)
        );
        db.RemoveRange(await db.Set<PayStructure>().Where(p => p.EmployeeId == id).ToListAsync(ct));
        await uploads.DeleteForOwnerAsync(FileOwnerKind.EmployeePicture, id, ct);
        db.Remove(person.Account);
        db.Remove(person.Employee);
        activity.Record(ActivityAction.InvitationCancelled, person.Employee);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        await uploads.RemoveReleasedBytesAsync(ct);
        return TypedResults.NoContent();
    }
}
