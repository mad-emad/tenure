using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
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
        Capabilities Can
    );

    /// <summary>The actions the caller may take on this person; the web app shows only these.</summary>
    public sealed record Capabilities(
        bool Edit,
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
        CancellationToken ct
    )
    {
        if (!access.IsAdmin && !access.IsSelf(id))
        {
            throw new DomainException(CommonErrors.Forbidden);
        }

        var today = clock.Today;
        var row = await EmployeeRows
            .Query(db)
            .AsNoTracking()
            .SingleOrDefaultAsync(r => r.Id == id, ct);
        if (row is null)
        {
            return TypedResults.NotFound();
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
                CapabilitiesOf(access, row, state, today)
            )
        );
    }

    private static Response ToResponse(
        EmployeeRow row,
        Employee employee,
        bool holds,
        IReadOnlyList<EmployeeRow> reports,
        LifecycleState state,
        InvitationState? invitation,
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
            can
        );

    /// <summary>
    /// The lifecycle table of PPL-40 to PPL-47 and the self-change rule (X-48) as flags. The API
    /// checks each again when the action is sent.
    /// </summary>
    internal static Capabilities CapabilitiesOf(
        Access access,
        EmployeeRow r,
        LifecycleState state,
        DateOnly today
    )
    {
        var admin = access.IsAdmin;
        var self = access.IsSelf(r.Id);
        var other = admin && !self;
        var ended = state == LifecycleState.Ended;
        return new Capabilities(
            Edit: admin,
            EditOwnContact: self,
            Invite: admin && state == LifecycleState.Invited,
            IssuePasswordResetLink: admin && state == LifecycleState.Active,
            CancelInvitation: other && state == LifecycleState.Invited,
            EndEmployment: other && !ended,
            ClearEndDate: other && !ended && r.EndDate is { } end && end >= today,
            Reactivate: other && ended,
            SuspendAccess: other && state == LifecycleState.Active && !r.AccessSuspended,
            RestoreAccess: other && !ended && r.AccessSuspended,
            ChangeAccountKind: other && !ended,
            ChangeCompensationPermission: access.HasCompensationPermission
                && !self
                && !ended
                && r.Kind == AccountKind.Admin,
            Comment: admin,
            ViewPay: access.CanViewPayOf(r.Id),
            ViewHistory: admin
        );
    }
}
