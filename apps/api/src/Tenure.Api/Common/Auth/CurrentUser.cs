using Tenure.Api.Common.Activity;

namespace Tenure.Api.Common.Auth;

/// <summary>
/// Who is calling (05-architecture.md §3.2). Filled once per request by session validation
/// (04-security.md SEC-10) from one fresh database load; never from the cookie's own claims
/// beyond the user id (SEC-09). Outside a session it is empty, and system work leaves the
/// actor null (API-29).
/// </summary>
public sealed class CurrentUser
{
    private SessionFacts? facts;
    private (Guid Id, string Name)? actingAs;

    public bool IsSignedIn => facts is not null;

    /// <summary>The caller's employee id, which is also the user id (03-data-model.md DM-60).</summary>
    public Guid EmployeeId => Facts.EmployeeId;

    public string DisplayName => Facts.DisplayName;

    public string Email => Facts.Email;

    public string TimeZone => Facts.TimeZone;

    public bool IsDemoOrganization => Facts.IsDemoOrganization;

    public DateTimeOffset? DemoEndsAt => Facts.DemoEndsAt;

    // The account kind and the compensation permission are read only by Access, Policies and
    // session validation (04-security.md AUTHZ-07); the source test checks the files that do.
    internal bool IsAdmin => Facts.IsAdmin;

    internal bool HasCompensationPermission => Facts.HasCompensationPermission;

    /// <summary>The person recorded as the actor of a write; null for system work (API-29).</summary>
    public Guid? ActorId => facts?.EmployeeId ?? actingAs?.Id;

    /// <summary>The actor's name for the audit entry, or the system actor (03-data-model.md DM-100).</summary>
    public string ActorName => facts?.DisplayName ?? actingAs?.Name ?? AuditEvent.SystemActorName;

    private SessionFacts Facts =>
        facts ?? throw new InvalidOperationException("No person is signed in on this request.");

    /// <summary>Called by session validation once the session has passed SEC-10.</summary>
    internal void SignIn(SessionFacts session)
    {
        if (facts is not null || actingAs is not null)
        {
            throw new InvalidOperationException("The current user is already set.");
        }

        facts = session;
    }

    /// <summary>
    /// Names the person an anonymous identity flow acts for (sign-in, a completed token), so
    /// the rows it writes carry that person as actor (03-data-model.md DM-14, DM-100).
    /// </summary>
    internal void ActAs(Guid employeeId, string name)
    {
        if (facts is not null || actingAs is not null)
        {
            throw new InvalidOperationException("The current user is already set.");
        }

        actingAs = (employeeId, name);
    }
}
