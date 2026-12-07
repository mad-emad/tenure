using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.OpenApi;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.RateLimiting;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Setup;

/// <summary>
/// <c>POST /api/v1/setup</c>: creates the organization and its first Admin, then signs the Admin
/// in (04-security.md SEC-33, 08-self-hosting.md HOST-55 to HOST-58).
/// </summary>
public static class CompleteSetup
{
    public sealed record Request : IValidatableObject
    {
        [Required, StringLength(SetupRules.CodeMaxLength)]
        public required string Code
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [Required, StringLength(SetupRules.OrganizationNameMaxLength)]
        public required string OrganizationName
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [Required, StringLength(SetupRules.TimeZoneMaxLength)]
        public required string TimeZone
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [Required, StringLength(3, MinimumLength = 3), CurrencyCode]
        public required string Currency
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [Required, StringLength(SetupRules.CompanyLegalNameMaxLength)]
        public required string CompanyLegalName
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [Required, StringLength(SetupRules.AdminNameMaxLength)]
        public required string AdminName
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [Required, EmailAddress, StringLength(PasswordRules.EmailMaxLength)]
        public required string AdminEmail
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [
            Required,
            StringLength(
                PasswordRules.PasswordMaxLength,
                MinimumLength = PasswordRules.PasswordMinLength
            )
        ]
        public required string Password { get; init; }

        [Required, StringLength(PasswordRules.PasswordMaxLength)]
        public required string ConfirmPassword { get; init; }

        // The attributes hold the maximum lengths of §6.2, so the contract states them; the minimum
        // lengths are checked here with their own messages. Every text is already cleaned (X-80).
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (
                !HasLength(
                    OrganizationName,
                    SetupRules.OrganizationNameMinLength,
                    SetupRules.OrganizationNameMaxLength
                )
            )
            {
                yield return Error(
                    "The organization name must be 2 to 100 characters.",
                    nameof(OrganizationName)
                );
            }

            if (
                !HasLength(
                    CompanyLegalName,
                    SetupRules.CompanyLegalNameMinLength,
                    SetupRules.CompanyLegalNameMaxLength
                )
            )
            {
                yield return Error(
                    "The company's legal name must be 2 to 150 characters.",
                    nameof(CompanyLegalName)
                );
            }

            if (!HasLength(AdminName, 1, SetupRules.AdminNameMaxLength))
            {
                yield return Error("Your name must be 1 to 100 characters.", nameof(AdminName));
            }

            if (!OrgClock.IsKnownZone(TimeZone))
            {
                yield return Error("Choose a time zone from the list.", nameof(TimeZone));
            }

            if (!Currencies.IsAllowed(Currency))
            {
                yield return Error("Choose a currency from the list.", nameof(Currency));
            }

            if (!PasswordRules.IsPasswordAllowed(Password, AdminEmail))
            {
                yield return Error(
                    "The password must not be your email address.",
                    nameof(Password)
                );
            }

            if (!string.Equals(Password, ConfirmPassword, StringComparison.Ordinal))
            {
                yield return Error("The passwords do not match.", nameof(ConfirmPassword));
            }
        }

        private static bool HasLength(string? value, int min, int max) =>
            value?.Length is { } length && length >= min && length <= max;

        private static ValidationResult Error(string message, string member) =>
            new(message, [member]);
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("", Handle)
            .WithName(nameof(CompleteSetup))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .AllowAnonymous()
            .IgnoreSession()
            .RequireRateLimiting(RateLimits.Setup);

    internal static async Task<Created> Handle(
        Request request,
        SetupCode code,
        IOrganizationFactory factory,
        AppDbContext db,
        TenantContext tenant,
        SessionIssuer sessions,
        CancellationToken ct
    )
    {
        if (!code.Matches(request.Code))
        {
            throw new DomainException(SetupErrors.InvalidCode);
        }

        // The factory takes the setup lock and re-checks availability in its transaction (HOST-55).
        var created = await factory.CreateAsync(
            OrganizationProfile.Minimal,
            new NewOrganization
            {
                Name = request.OrganizationName,
                TimeZone = request.TimeZone,
                Currency = request.Currency,
                CompanyName = request.CompanyLegalName,
                AdminName = request.AdminName,
                AdminEmail = request.AdminEmail,
                AdminPassword = request.Password,
                IsFirstRunSetup = true,
            },
            ct
        );
        code.Discard();

        // Setup enters the organization it has just created, to sign its Admin in (ISO-05).
        using var entered = tenant.Enter(created.OrganizationId);
        var admin = await db.Set<Account>().SingleAsync(a => a.Id == created.AdminEmployeeId, ct);
        await sessions.SignInAsync(admin, demoExpiresAt: null);
        return TypedResults.Created();
    }
}
