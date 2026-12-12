using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Common.Auth;

/// <summary>
/// The one service that answers resource questions (04-security.md AUTHZ-06): self, manager of
/// the person, may decide a request, not one's own record, and the scope of a list. Handlers ask
/// it instead of comparing account kinds or ids themselves (AUTHZ-07, API-24).
/// </summary>
public sealed class Access(CurrentUser user, AppDbContext db, OrgClock clock)
{
    /// <summary>The caller is an Admin (area facts for <c>can</c> flags, API-25).</summary>
    public bool IsAdmin => user.IsSignedIn && user.IsAdmin;

    /// <summary>The caller holds the compensation permission.</summary>
    public bool HasCompensationPermission => IsAdmin && user.HasCompensationPermission;

    /// <summary>The caller is that person.</summary>
    public bool IsSelf(Guid personId) => user.IsSignedIn && user.EmployeeId == personId;

    /// <summary>
    /// The caller may see that person's pay: their own, or anyone's with the compensation
    /// permission (COMP-20, COMP-21).
    /// </summary>
    public bool CanViewPayOf(Guid personId) => IsSelf(personId) || HasCompensationPermission;

    /// <summary>
    /// The caller may see pay data about anyone, such as compensation events in the audit trail or
    /// pay on offers (COMP-20, SEC-84).
    /// </summary>
    public bool CanViewAnyonesPay => HasCompensationPermission;

    /// <summary>That person's direct reporting manager is the caller, today.</summary>
    public Task<bool> IsManagerOfAsync(Guid personId, CancellationToken ct) =>
        user.IsSignedIn
            ? db.Set<Employee>()
                .AnyAsync(e => e.Id == personId && e.ReportingManagerId == user.EmployeeId, ct)
            : Task.FromResult(false);

    /// <summary>The caller has at least one direct report today (the <c>isManager</c> capability).</summary>
    public Task<bool> HasDirectReportsAsync(CancellationToken ct) =>
        user.IsSignedIn
            ? DirectReports.AnyAsync(db, user.EmployeeId, clock.Today, ct)
            : Task.FromResult(false);

    /// <summary>
    /// Refuses an Admin or compensation action on the caller's own record with 403
    /// <c>people.self_change</c> (AUTHZ-14).
    /// </summary>
    public void EnsureNotSelf(Guid personId)
    {
        if (IsSelf(personId))
        {
            throw new DomainException(AccessErrors.SelfChange);
        }
    }

    /// <summary>
    /// AUTHZ-10: the caller is not the requester (nor, for a termination, its filer), and is
    /// eligible for the decision (AUTHZ-11). Throws the module's own-request code or 403
    /// <c>common.forbidden</c>.
    /// </summary>
    public async Task EnsureMayDecideAsync(
        DecisionKind kind,
        Guid requesterId,
        CancellationToken ct,
        Guid? filedById = null
    )
    {
        if (
            IsExcluded(requesterId, filedById)
            && !await IsSoleAdminPaymentAsync(kind, requesterId, ct)
        )
        {
            throw new DomainException(OwnRequestError(kind));
        }

        if (!await IsEligibleAsync(kind, requesterId, ct))
        {
            throw new DomainException(CommonErrors.Forbidden);
        }
    }

    /// <summary>The same rule as <see cref="EnsureMayDecideAsync"/>, as a <c>can</c> flag.</summary>
    public async Task<bool> CanDecideAsync(
        DecisionKind kind,
        Guid requesterId,
        CancellationToken ct,
        Guid? filedById = null
    ) =>
        (
            !IsExcluded(requesterId, filedById)
            || await IsSoleAdminPaymentAsync(kind, requesterId, ct)
        ) && await IsEligibleAsync(kind, requesterId, ct);

    /// <summary>
    /// Everyone who could take the decision now: the eligible deciders of AUTHZ-11 who are
    /// activated, not suspended and not ended, without the requester and the filer (AUTHZ-13).
    /// An empty set means the system takes the step.
    /// </summary>
    public async Task<IReadOnlyList<Guid>> EligibleDecidersAsync(
        DecisionKind kind,
        Guid requesterId,
        CancellationToken ct,
        Guid? filedById = null
    )
    {
        var today = clock.Today;
        var managerId = AllowsManager(kind)
            ? await db.Set<Employee>()
                .Where(e => e.Id == requesterId)
                .Select(e => e.ReportingManagerId)
                .SingleOrDefaultAsync(ct)
            : null;

        var deciders = await (
            from account in db.Set<Account>()
            join employee in db.Set<Employee>() on account.Id equals employee.Id
            where
                (account.Kind == AccountKind.Admin || account.Id == managerId)
                && account.ActivatedAt != null
                && account.AccessSuspendedAt == null
                && (employee.EndDate == null || employee.EndDate >= today)
                && account.Id != requesterId
                && account.Id != filedById
            orderby account.Id
            select account.Id
        ).ToListAsync(ct);
        return deciders;
    }

    /// <summary>
    /// The organization's active Admins as a query: activated, not suspended and not ended today
    /// (AUTHZ-07). Compose it into another query (<c>ids.Contains(e.Id)</c>) or list it.
    /// </summary>
    public IQueryable<Guid> ActiveAdminIds()
    {
        var today = clock.Today;
        return from account in db.Set<Account>()
            join employee in db.Set<Employee>() on account.Id equals employee.Id
            where
                account.Kind == AccountKind.Admin
                && account.ActivatedAt != null
                && account.AccessSuspendedAt == null
                && (employee.EndDate == null || employee.EndDate >= today)
            select account.Id;
    }

    /// <summary>
    /// The predicate of a list endpoint's scope (AUTHZ-09), applied in the query.
    /// <paramref name="person"/> selects the person each row belongs to.
    /// </summary>
    public IQueryable<T> Scope<T>(
        IQueryable<T> query,
        ListScope scope,
        Expression<Func<T, Guid>> person
    )
    {
        if (!user.IsSignedIn)
        {
            return query.Where(_ => false);
        }

        var me = user.EmployeeId;
        var parameter = person.Parameters[0];
        Expression body = scope switch
        {
            ListScope.Me => Expression.Equal(person.Body, QueryParameter.Of(me)),
            ListScope.Team => Expression.Call(
                typeof(Queryable),
                nameof(Queryable.Contains),
                [typeof(Guid)],
                DirectReports.Of(db, me, clock.Today).Select(e => e.Id).Expression,
                person.Body
            ),
            _ => Expression.Constant(true),
        };
        return query.Where(Expression.Lambda<Func<T, bool>>(body, parameter));
    }

    private bool IsExcluded(Guid requesterId, Guid? filedById) =>
        IsSelf(requesterId) || (filedById is { } filer && IsSelf(filer));

    private async Task<bool> IsEligibleAsync(
        DecisionKind kind,
        Guid requesterId,
        CancellationToken ct
    ) => IsAdmin || (AllowsManager(kind) && await IsManagerOfAsync(requesterId, ct));

    // D64: the sole Admin may record their own automatically approved loan paid out and
    // completed, because nobody else can (AUTHZ-14, 02-rules/compensation-and-loans.md LOAN-17).
    private async Task<bool> IsSoleAdminPaymentAsync(
        DecisionKind kind,
        Guid requesterId,
        CancellationToken ct
    ) =>
        kind == DecisionKind.LoanPayment
        && IsSelf(requesterId)
        && IsAdmin
        && (await EligibleDecidersAsync(kind, requesterId, ct)).Count == 0;

    private static bool AllowsManager(DecisionKind kind) =>
        kind
            is DecisionKind.Leave
                or DecisionKind.AttendanceCorrection
                or DecisionKind.ExpenseClaim;

    private static ErrorCode OwnRequestError(DecisionKind kind) =>
        kind switch
        {
            DecisionKind.Leave => AccessErrors.LeaveOwnRequest,
            DecisionKind.AttendanceCorrection => AccessErrors.AttendanceOwnRequest,
            DecisionKind.ExpenseClaim or DecisionKind.ExpensePayment =>
                AccessErrors.ExpensesOwnRequest,
            DecisionKind.Loan or DecisionKind.LoanPayment => AccessErrors.CompensationOwnRequest,
            DecisionKind.Exit => AccessErrors.ExitsOwnRequest,
            DecisionKind.Document => AccessErrors.DocumentsOwnRequest,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };
}
