using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.People.Employees;

/// <summary>
/// <c>GET /api/v1/employees/{id}/profile</c>: the private profile, for self and Admin only
/// (PPL-62, AUTHZ-28), with what the caller may do on it. No pay field (AUTHZ-30).
/// </summary>
public static class GetEmployeeProfile
{
    public sealed record Response(
        Guid Id,
        string Name,
        string EmployeeNumber,
        string JobTitle,
        string WorkEmail,
        string? PictureUrl,
        Guid CompanyId,
        string CompanyName,
        Guid? DepartmentId,
        string? DepartmentName,
        Guid? ReportingManagerId,
        string? ReportingManagerName,
        DateOnly JoiningDate,
        WorkType WorkType,
        TimeType TimeType,
        NoticePeriod NoticePeriod,
        string WorkLocation,
        Gender? Gender,
        DateOnly? DateOfBirth,
        string Nationality,
        MaritalStatus? MaritalStatus,
        string Phone,
        string PersonalEmail,
        string Address,
        string EmergencyContactName,
        string EmergencyContactPhone,
        string EmergencyContactRelation,
        LifecycleState State,
        DateOnly? EndDate,
        EmploymentEndReason? EndReason,
        bool AccessSuspended,
        AccountKind AccountKind,
        bool HoldsCompensationPermission,
        InvitationState? InvitationState,
        DateTimeOffset? InvitationExpiresAt,
        IReadOnlyList<EmployeeCard> DirectReports,
        CurrentShift? CurrentShift,
        bool IsDemoPerson,
        Capabilities Can
    );

    /// <summary>The shift in force today (PPL-02 profile table, SHF-21).</summary>
    public sealed record CurrentShift(Guid Id, string Name);

    /// <summary>The actions the caller may take on this person; the web app shows only these.</summary>
    public sealed record Capabilities(
        bool Edit,
        bool ChangeWorkEmail,
        bool ChangeReportingManager,
        bool EditOwnContact,
        bool Invite,
        bool IssuePasswordResetLink,
        bool CancelInvitation,
        bool EndEmployment,
        bool ClearEndDate,
        bool Reactivate,
        bool SuspendAccess,
        bool RestoreAccess,
        bool ChangeAccountKind,
        bool ChangeCompensationPermission,
        bool Comment,
        bool ViewPay,
        bool ViewHistory
    );

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/{id:guid}/profile", Handle)
            .WithName(nameof(GetEmployeeProfile))
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Results<Ok<Response>, NotFound>> Handle(
        Guid id,
        AppDbContext db,
        Access access,
        OrgClock clock,
        PeopleGuards guards,
        CancellationToken ct
    )
    {
        var today = clock.Today;
        var row = await EmployeeRows
            .Query(db)
            .AsNoTracking()
            .SingleOrDefaultAsync(r => r.Id == id, ct);
        if (row is null)
        {
            return TypedResults.NotFound();
        }

        // AUTHZ-05: existence (404) before authorization (403).
        if (!access.IsAdmin && !access.IsSelf(id))
        {
            throw new DomainException(CommonErrors.Forbidden);
        }

        var employee = await db.Set<Employee>().AsNoTracking().SingleAsync(e => e.Id == id, ct);
        var holds = await db.Set<Account>()
            .Where(a => a.Id == id)
            .Select(a => a.HasCompensationPermission)
            .SingleAsync(ct);
        var reports = await EmployeeRows
            .Query(db)
            .AsNoTracking()
            .Where(r => r.ReportingManagerId == id && (r.EndDate == null || r.EndDate >= today))
            .OrderBy(r => r.Name)
            .ThenBy(r => r.Id)
            .ToListAsync(ct);

        var shift = await CurrentShiftAsync(db, row, today, ct);
        var demo = await guards.IsDemoPersonAsync(id, ct);
        var state = row.StateOn(today);
        var invitation =
            state == LifecycleState.Invited
                ? PeopleRules.InvitationStateOf(row.InvitationExpiresAt, clock.Now)
                : (InvitationState?)null;
        return TypedResults.Ok(
            ToResponse(
                row,
                employee,
                holds,
                reports,
                state,
                invitation,
                shift,
                demo,
                CapabilitiesOf(access, row, state, today, demo, holds)
            )
        );
    }

    // SHF-21: the change with the latest date on or before today; none before the first change
    // and none after the end date.
    private static Task<CurrentShift?> CurrentShiftAsync(
        AppDbContext db,
        EmployeeRow row,
        DateOnly today,
        CancellationToken ct
    ) =>
        row.EndDate is { } end && end < today
            ? Task.FromResult<CurrentShift?>(null)
            : (
                from assignment in db.Set<ShiftAssignment>()
                join shift in db.Set<Shift>() on assignment.ShiftId equals shift.Id
                where assignment.EmployeeId == row.Id && assignment.StartsOn <= today
                orderby assignment.StartsOn descending
                select new CurrentShift(shift.Id, shift.Name)
            ).FirstOrDefaultAsync(ct);

    private static Response ToResponse(
        EmployeeRow row,
        Employee employee,
        bool holds,
        IReadOnlyList<EmployeeRow> reports,
        LifecycleState state,
        InvitationState? invitation,
        CurrentShift? shift,
        bool demo,
        Capabilities can
    ) =>
        new Response(
            row.Id,
            row.Name,
            row.EmployeeNumber,
            row.JobTitle,
            row.WorkEmail,
            row.PictureUrl,
            row.CompanyId,
            row.CompanyName,
            row.DepartmentId,
            row.DepartmentName,
            row.ReportingManagerId,
            row.ReportingManagerName,
            row.JoiningDate,
            employee.WorkType,
            employee.TimeType,
            employee.NoticePeriod,
            employee.WorkLocation,
            employee.Gender,
            employee.DateOfBirth,
            employee.Nationality,
            employee.MaritalStatus,
            employee.Phone,
            employee.PersonalEmail,
            employee.Address,
            employee.EmergencyContactName,
            employee.EmergencyContactPhone,
            employee.EmergencyContactRelation,
            state,
            row.EndDate,
            employee.EndReason,
            row.AccessSuspended,
            row.Kind,
            holds,
            invitation,
            invitation is null ? null : row.InvitationExpiresAt,
            [.. reports.Select(ListDirectory.ToCard)],
            shift,
            demo,
            can
        );

    /// <summary>
    /// The lifecycle table of PPL-40 to PPL-47, the self-change rule (X-48) and the demo people's
    /// protection (DEMO-22) as flags. The API checks each again when the action is sent.
    /// </summary>
    internal static Capabilities CapabilitiesOf(
        Access access,
        EmployeeRow r,
        LifecycleState state,
        DateOnly today,
        bool demo,
        bool holds
    )
    {
        var admin = access.IsAdmin;
        var self = access.IsSelf(r.Id);
        var other = admin && !self;
        var ended = state == LifecycleState.Ended;
        return new Capabilities(
            Edit: admin,
            ChangeWorkEmail: admin && !demo,
            ChangeReportingManager: admin && !demo,
            EditOwnContact: self,
            Invite: admin && state == LifecycleState.Invited,
            IssuePasswordResetLink: admin && state == LifecycleState.Active && !r.AccessSuspended,
            CancelInvitation: other && state == LifecycleState.Invited,
            EndEmployment: other && !ended && !demo,
            ClearEndDate: other && !ended && r.EndDate is { } end && end >= today,
            Reactivate: other && ended,
            SuspendAccess: other && state == LifecycleState.Active && !r.AccessSuspended && !demo,
            RestoreAccess: other && !ended && r.AccessSuspended,
            ChangeAccountKind: other && !ended && !demo,
            // DEMO-22 protects only removing it from a demo person who holds it.
            ChangeCompensationPermission: access.HasCompensationPermission
                && !self
                && !ended
                && r.Kind == AccountKind.Admin
                && !(demo && holds),
            Comment: admin,
            ViewPay: access.CanViewPayOf(r.Id),
            ViewHistory: admin
        );
    }
}
