using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Leave.Requests;

internal static class LeaveRequestAccess
{
    public static async Task EnsureReadAsync(Access access, Guid employeeId, CancellationToken ct)
    {
        if (
            !access.IsSelf(employeeId)
            && !access.IsAdmin
            && !await access.IsManagerOfAsync(employeeId, ct)
        )
        {
            throw new DomainException(CommonErrors.Forbidden);
        }
    }

    public static async Task<LeaveRequest> LockAsync(
        AppDbContext db,
        RowLocks locks,
        Access access,
        Guid id,
        CancellationToken ct,
        bool decision = true
    )
    {
        var employeeId = await db.Set<LeaveRequest>()
            .Where(row => row.Id == id)
            .Select(row => (Guid?)row.EmployeeId)
            .SingleOrDefaultAsync(ct);
        if (employeeId is not { } owner)
        {
            var allowed = !decision || access.IsAdmin || await access.HasDirectReportsAsync(ct);
            throw new DomainException(allowed ? CommonErrors.NotFound : CommonErrors.Forbidden);
        }

        await locks.LockAsync<Employee>(owner, ct);
        return await db.RequireAsync<LeaveRequest>(id, ct);
    }

    public static async Task EnsureMayDecideAsync(
        Access access,
        LeaveRequest request,
        CancellationToken ct
    )
    {
        await access.EnsureMayDecideAsync(DecisionKind.Leave, request.EmployeeId, ct);
        if (request.Status != LeaveRequestStatus.Waiting)
        {
            throw DomainException.StateChanged(request.Status);
        }
    }
}
