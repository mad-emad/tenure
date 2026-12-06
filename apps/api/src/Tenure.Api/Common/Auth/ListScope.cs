namespace Tenure.Api.Common.Auth;

/// <summary>The scope a list endpoint fixes (04-security.md AUTHZ-09).</summary>
public enum ListScope
{
    /// <summary><c>/me/…</c>: the caller's own records.</summary>
    Me,

    /// <summary><c>/team/…</c>: the records of the caller's direct reports.</summary>
    Team,

    /// <summary>The unprefixed module list: everyone's records.</summary>
    Everyone,
}
