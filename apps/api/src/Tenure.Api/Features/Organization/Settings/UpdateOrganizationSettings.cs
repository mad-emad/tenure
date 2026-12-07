using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.OpenApi;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Organization.Domain;
using OrganizationRow = Tenure.Api.Features.Organization.Domain.Organization;

namespace Tenure.Api.Features.Organization.Settings;

/// <summary>
/// <c>PUT /api/v1/organization</c>: an Admin changes the name, time zone, currency or
/// employee-number prefix (ORG-02 to ORG-05, ORG-07). The currency changes only while the
/// organization holds no amount (ORG-04); a new time zone rewrites nothing stored (X-08).
/// </summary>
public static class UpdateOrganizationSettings
{
    public sealed record Request : IValidatableObject
    {
        [Required, StringLength(OrganizationRow.NameMaxLength)]
        public required string Name
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [Required, StringLength(OrganizationRow.TimeZoneMaxLength)]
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

        [
            Required,
            StringLength(OrganizationRow.EmployeeNumberPrefixMaxLength),
            RegularExpression(
                "^[A-Za-z0-9-]+$",
                ErrorMessage = "Use letters A to Z, digits and hyphens only."
            )
        ]
        public required string EmployeeNumberPrefix
        {
            get;
            init => field = TextInput.Clean(value);
        }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (TimeZone is not null && !OrgClock.IsKnownZone(TimeZone))
            {
                yield return new("Choose a time zone from the list.", [nameof(TimeZone)]);
            }

            if (Currency is not null && !Currencies.IsAllowed(Currency))
            {
                yield return new("Choose a currency from the list.", [nameof(Currency)]);
            }
        }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("", Handle)
            .WithName(nameof(UpdateOrganizationSettings))
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<OrganizationSettingsResponse>> Handle(
        Request request,
        AppDbContext db,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var organization = await db.CurrentOrganization.SingleAsync(ct);
        // The prefix is stored upper-case (ORG-05).
        var prefix = request.EmployeeNumberPrefix.ToUpperInvariant();

        if (
            !string.Equals(organization.Currency, request.Currency, StringComparison.Ordinal)
            && await CurrencyUse.AnyAmountAsync(db, ct)
        )
        {
            throw new DomainException(OrganizationErrors.CurrencyInUse);
        }

        List<FieldChange> changes = [];
        Compare(changes, "name", organization.Name, request.Name);
        Compare(changes, "timeZone", organization.TimeZone, request.TimeZone);
        Compare(changes, "currency", organization.Currency, request.Currency);
        Compare(changes, "employeeNumberPrefix", organization.EmployeeNumberPrefix, prefix);

        if (changes.Count > 0)
        {
            organization.ChangeSettings(request.Name, request.TimeZone, request.Currency, prefix);
            activity.Record(ActivityAction.Updated, organization, new ActivityDetails(changes));
            await db.SaveChangesAsync(ct);
        }

        return TypedResults.Ok(await GetOrganizationSettings.ReadAsync(db, ct));
    }

    private static void Compare(List<FieldChange> changes, string field, string from, string to)
    {
        if (!string.Equals(from, to, StringComparison.Ordinal))
        {
            changes.Add(new FieldChange(field, from, to));
        }
    }
}
