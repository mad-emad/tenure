using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Persistence;
using OrganizationRow = Tenure.Api.Features.Organization.Domain.Organization;

namespace Tenure.Api.Features.Organization.About;

/// <summary>
/// <c>PUT /api/v1/about</c>: an Admin edits the hero text, mission and values, each plain text
/// that may be empty (ORG-40, ORG-41).
/// </summary>
public static class UpdateAbout
{
    public sealed record Request
    {
        [StringLength(OrganizationRow.HeroTextMaxLength)]
        public string? HeroText
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [StringLength(OrganizationRow.MissionTextMaxLength)]
        public string? MissionText
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [StringLength(OrganizationRow.ValuesTextMaxLength)]
        public string? ValuesText
        {
            get;
            init => field = TextInput.Clean(value);
        }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPut("", Handle).WithName(nameof(UpdateAbout)).RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<AboutResponse>> Handle(
        Request request,
        AppDbContext db,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var organization = await db.CurrentOrganization.SingleAsync(ct);
        var (hero, mission, values) = (
            request.HeroText ?? "",
            request.MissionText ?? "",
            request.ValuesText ?? ""
        );
        List<FieldChange> changes = [];
        Compare(changes, "heroText", organization.HeroText, hero);
        Compare(changes, "missionText", organization.MissionText, mission);
        Compare(changes, "valuesText", organization.ValuesText, values);
        if (changes.Count > 0)
        {
            organization.ChangeAbout(hero, mission, values);
            activity.Record(ActivityAction.Updated, organization, new ActivityDetails(changes));
            await db.SaveChangesAsync(ct);
        }

        return TypedResults.Ok(await AboutResponse.ReadAsync(db, ct));
    }

    private static void Compare(List<FieldChange> changes, string field, string from, string to)
    {
        if (!string.Equals(from, to, StringComparison.Ordinal))
        {
            changes.Add(new FieldChange(field, from, to));
        }
    }
}
