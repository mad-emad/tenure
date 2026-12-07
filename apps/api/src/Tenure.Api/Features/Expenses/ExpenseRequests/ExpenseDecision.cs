using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Expenses.Domain;

namespace Tenure.Api.Features.Expenses.ExpenseRequests;

/// <summary>The checks before a decision or "Mark paid" (EXP-20, EXP-23, AUTHZ-10, X-43).</summary>
internal static class ExpenseDecision
{
    public static async Task<bool> CanReadAsync(
        Access access,
        Guid employeeId,
        CancellationToken ct
    ) =>
        access.IsSelf(employeeId)
        || access.IsAdmin
        || await access.IsManagerOfAsync(employeeId, ct);

    /// <summary>
    /// Loads a request the caller may take <paramref name="kind"/> on, in the status that step
    /// waits for. A caller who can decide nothing (neither an Admin nor anyone's manager) is
    /// refused with 403 whatever the id, except on their own request, which answers the
    /// own-request code (AUTHZ-05, AUTHZ-10); the state comes last (AUTHZ-10 step 3).
    /// </summary>
    public static async Task<ExpenseRequest> RequireDecidableAsync(
        AppDbContext db,
        Access access,
        Guid id,
        DecisionKind kind,
        CancellationToken ct
    )
    {
        var request = await db.Set<ExpenseRequest>().SingleOrDefaultAsync(r => r.Id == id, ct);
        if (request is null)
        {
            throw new DomainException(
                access.IsAdmin || await access.HasDirectReportsAsync(ct)
                    ? CommonErrors.NotFound
                    : CommonErrors.Forbidden
            );
        }

        await access.EnsureMayDecideAsync(kind, request.EmployeeId, ct);
        var expected =
            kind == DecisionKind.ExpensePayment
                ? ExpenseRequestStatus.Approved
                : ExpenseRequestStatus.Waiting;
        if (request.Status != expected)
        {
            throw DomainException.StateChanged(request.Status);
        }

        return request;
    }

    /// <summary>
    /// Loads a request its owner may change (edit, withdraw, receipts): another person's request
    /// is 403 and one that has left Waiting is 409 (EXP-14 to EXP-16).
    /// </summary>
    public static async Task<ExpenseRequest> RequireOwnWaitingAsync(
        AppDbContext db,
        Access access,
        Guid id,
        CancellationToken ct
    )
    {
        var request = await db.RequireAsync<ExpenseRequest>(id, ct);
        if (!access.IsSelf(request.EmployeeId))
        {
            throw new DomainException(CommonErrors.Forbidden);
        }

        request.EnsureWaiting();
        return request;
    }
}
