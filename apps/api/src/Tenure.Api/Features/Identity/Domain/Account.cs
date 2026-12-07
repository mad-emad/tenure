using System.Globalization;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Identity.Domain;

/// <summary>
/// The sign-in identity of one employee and the ASP.NET Core Identity user entity
/// (03-data-model.md DM-34). Its id is the employee's id (DM-6).
/// </summary>
public sealed class Account : IdentityUser<Guid>, ITenantOwned, IAudited
{
    public const int EmailMaxLength = 256;
    public const int MaxFailedSignIns = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private Account() { } // for EF Core

    public Account(Guid employeeId, string email, AccountKind kind, bool hasCompensationPermission)
    {
        Id = employeeId;
        Kind = kind;
        HasCompensationPermission = hasCompensationPermission && kind == AccountKind.Admin;
        LockoutEnabled = true;
        ChangeEmail(email);
        ConcurrencyStamp = NewStamp();
    }

    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public AccountKind Kind { get; private set; }
    public bool HasCompensationPermission { get; private set; }
    public DateTimeOffset? ActivatedAt { get; private set; }
    public DateTimeOffset? AccessSuspendedAt { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    /// <summary>Trimmed, then upper-cased with the invariant culture, as Identity does (04-security.md SEC-01).</summary>
    public static string Normalize(string email) => email.Trim().ToUpperInvariant();

    /// <summary>
    /// The account may sign in: Active (activated, not Ended), access not suspended, and an end
    /// date, if any, today or later in the organization's time zone (SEC-13, DM-41).
    /// </summary>
    public bool MaySignIn(Employee employee, DateOnly organizationToday) =>
        ActivatedAt is not null
        && AccessSuspendedAt is null
        && (employee.EndDate is null || employee.EndDate >= organizationToday);

    public bool IsLockedOut(DateTimeOffset now) => LockoutEnd is { } end && end > now;

    /// <summary>
    /// Sets the sign-in email and ends every session, because the account is now someone else's
    /// address (SEC-12).
    /// </summary>
    public void ChangeEmail(string email)
    {
        var trimmed = email.Trim();
        Email = trimmed;
        UserName = trimmed;
        NormalizedEmail = Normalize(trimmed);
        NormalizedUserName = NormalizedEmail;
        RotateSecurityStamp();
    }

    /// <summary>
    /// Changes the account kind and ends every session (SEC-12). An Employee holds no
    /// compensation permission (PPL-86).
    /// </summary>
    public void ChangeKind(AccountKind kind)
    {
        Kind = kind;
        if (kind != AccountKind.Admin)
        {
            HasCompensationPermission = false;
        }

        RotateSecurityStamp();
    }

    /// <summary>
    /// Grants or revokes the compensation permission, which only an Admin holds (PPL-86), and
    /// ends every session (SEC-12).
    /// </summary>
    public void SetCompensationPermission(bool holds)
    {
        HasCompensationPermission = holds && Kind == AccountKind.Admin;
        RotateSecurityStamp();
    }

    /// <summary>Ends every session of this account at once (SEC-12).</summary>
    public void RotateSecurityStamp() => SecurityStamp = NewStamp();

    /// <summary>Identity's counter: five consecutive failures lock the account for 15 minutes (SEC-05).</summary>
    public void RecordFailedSignIn(DateTimeOffset now)
    {
        AccessFailedCount++;
        if (AccessFailedCount >= MaxFailedSignIns)
        {
            LockoutEnd = now + LockoutDuration;
            AccessFailedCount = 0;
        }
    }

    public void RecordSuccessfulSignIn() => AccessFailedCount = 0;

    /// <summary>Sets a new password hash, ends every session and clears the lockout (SEC-12, SEC-05, SEC-24).</summary>
    public void SetPasswordHash(string passwordHash)
    {
        PasswordHash = passwordHash;
        AccessFailedCount = 0;
        LockoutEnd = null;
        RotateSecurityStamp();
    }

    /// <summary>Access is suspended: sign-in is refused and every session ends at once (SEC-12, SEC-13).</summary>
    public void SuspendAccess(DateTimeOffset now)
    {
        AccessSuspendedAt ??= now;
        RotateSecurityStamp();
    }

    public void RestoreAccess() => AccessSuspendedAt = null;

    /// <summary>The invitation is accepted: the account becomes Active and the address is proven (DM-34).</summary>
    public void Activate(DateTimeOffset now)
    {
        ActivatedAt ??= now;
        EmailConfirmed = true;
    }

    private static string NewStamp() =>
        Convert
            .ToHexString(RandomNumberGenerator.GetBytes(20))
            .ToLower(CultureInfo.InvariantCulture);
}
