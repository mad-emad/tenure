using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Files;
using Tenure.Api.Features.Organization.Settings;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Organization;

/// <summary>
/// The organization's settings and logo (02-rules/organization.md ORG-02 to ORG-07). Who may call
/// each endpoint is proven for every caller by <see cref="OrganizationAccessMatrix"/>.
/// </summary>
[Trait("Kind", "Integration")]
public sealed class SettingsEndpointsTests(TestHost host)
{
    private const string Settings = "/api/v1/organization";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "ORG-05")]
    public async Task Admin_reads_the_settings_with_the_default_numbering()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        var settings = await admin.GetFromJsonAsync<OrganizationSettingsResponse>(Settings, Ct);

        Assert.Equal(TestOrganization.TimeZone, settings!.TimeZone);
        Assert.Equal("USD", settings.Currency);
        Assert.Equal("EMP-", settings.EmployeeNumberPrefix);
        // The first Admin took number 1 at setup.
        Assert.Equal(2, settings.NextEmployeeNumber);
        Assert.Null(settings.LogoUrl);
        Assert.True(settings.CanChangeCurrency);
    }

    [Fact]
    [Trait("Req", "ORG-07")]
    [Trait("Req", "X-45")]
    public async Task Admin_changes_the_settings_and_each_change_is_audited_with_old_and_new_value()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var before = await admin.GetFromJsonAsync<OrganizationSettingsResponse>(Settings, Ct);

        using var response = await admin.PutAsJsonAsync(
            Settings,
            new
            {
                name = "  Acme Works ",
                timeZone = "Asia/Dubai",
                currency = "EUR",
                employeeNumberPrefix = "acme-",
            },
            Ct
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var settings = await response.Content.ReadFromJsonAsync<OrganizationSettingsResponse>(Ct);
        Assert.Equal(
            new OrganizationSettingsResponse(
                "Acme Works",
                "Asia/Dubai",
                "EUR",
                "ACME-",
                2,
                null,
                true
            ),
            settings
        );
        var changes = await ChangesAsync(org);
        Assert.Equal(
            [
                ("name", before!.Name, "Acme Works"),
                ("timeZone", TestOrganization.TimeZone, "Asia/Dubai"),
                ("currency", "USD", "EUR"),
                ("employeeNumberPrefix", "EMP-", "ACME-"),
            ],
            changes
        );
    }

    [Fact]
    [Trait("Req", "ORG-05")]
    public async Task A_new_prefix_applies_only_to_numbers_allocated_afterwards()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var first = await org.AddPersonAsync(Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.PutAsJsonAsync(Settings, Body(prefix: "NEW-"), Ct);
        var second = await org.AddPersonAsync(Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var numbers = await org.ReadAsync(db =>
            db.Set<Tenure.Api.Features.People.Domain.Employee>()
                .Where(e => e.Id == first.Id || e.Id == second.Id)
                .OrderBy(e => e.EmployeeNumber)
                .Select(e => e.EmployeeNumber)
                .ToListAsync(Ct)
        );
        Assert.Equal(["EMP-0002", "NEW-0003"], numbers);
    }

    [Theory]
    [Trait("Req", "ORG-03")]
    [Trait("Req", "ORG-04")]
    [Trait("Req", "ORG-05")]
    [InlineData("timeZone", "Mars/Olympus", "USD", "EMP-")]
    [InlineData("currency", TestOrganization.TimeZone, "JPY", "EMP-")]
    [InlineData("employeeNumberPrefix", TestOrganization.TimeZone, "USD", "EMP_")]
    [InlineData("employeeNumberPrefix", TestOrganization.TimeZone, "USD", "TOO-LONG-PREFIX")]
    [InlineData("employeeNumberPrefix", TestOrganization.TimeZone, "USD", "  ")]
    public async Task An_invalid_setting_is_a_validation_error_on_its_field(
        string field,
        string timeZone,
        string currency,
        string prefix
    )
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.PutAsJsonAsync(
            Settings,
            new
            {
                name = "Acme",
                timeZone,
                currency,
                employeeNumberPrefix = prefix,
            },
            Ct
        );

        var problem = await Problems.AssertAsync(
            response,
            HttpStatusCode.BadRequest,
            "common.validation_failed"
        );
        Assert.True(problem.GetProperty("errors").TryGetProperty(field, out _));
    }

    [Fact]
    [Trait("Req", "ORG-04")]
    public async Task The_currency_cannot_change_once_an_amount_exists()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        await org.SetBasicSalaryAsync(org.Admin, 4000m, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var refused = await admin.PutAsJsonAsync(Settings, Body(currency: "EUR"), Ct);
        using var kept = await admin.PutAsJsonAsync(Settings, Body(name: "Renamed"), Ct);

        await Problems.AssertAsync(
            refused,
            HttpStatusCode.Conflict,
            "organization.currency_in_use"
        );
        var settings = await kept.Content.ReadFromJsonAsync<OrganizationSettingsResponse>(Ct);
        Assert.Equal(
            ("Renamed", "USD", false),
            (settings!.Name, settings.Currency, settings.CanChangeCurrency)
        );
    }

    [Fact]
    [Trait("Req", "ORG-07")]
    public async Task Saving_unchanged_settings_records_nothing()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var current = await admin.GetFromJsonAsync<OrganizationSettingsResponse>(Settings, Ct);

        using var response = await admin.PutAsJsonAsync(Settings, Body(current!.Name), Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(await ChangesAsync(org));
    }

    [Fact]
    [Trait("Req", "ORG-06")]
    public async Task Admin_uploads_replaces_and_removes_the_logo_which_the_session_shows()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var first = await admin.PutAsync(
            $"{Settings}/logo",
            ImageForms.Picture("one.png"),
            Ct
        );
        using var second = await admin.PutAsync(
            $"{Settings}/logo",
            ImageForms.Picture("two.png"),
            Ct
        );
        var session = await admin.GetFromJsonAsync<JsonElement>("/api/v1/session", Ct);
        var logos = await LogoNamesAsync(org);
        using var removed = await admin.DeleteAsync($"{Settings}/logo", Ct);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var settings = await second.Content.ReadFromJsonAsync<OrganizationSettingsResponse>(Ct);
        Assert.StartsWith("/api/v1/files/", settings!.LogoUrl, StringComparison.Ordinal);
        Assert.Equal(
            settings.LogoUrl,
            session.GetProperty("organization").GetProperty("logoUrl").GetString()
        );
        Assert.Equal(["two.png"], logos);
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.Empty(await LogoNamesAsync(org));
    }

    [Fact]
    [Trait("Req", "X-61")]
    public async Task A_logo_that_is_not_an_image_is_refused()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.PutAsync(
            $"{Settings}/logo",
            ImageForms.File(ImageForms.Pdf, "logo.pdf", "application/pdf"),
            Ct
        );

        await Problems.AssertAsync(
            response,
            HttpStatusCode.UnprocessableEntity,
            "common.file_type_not_allowed"
        );
    }

    [Fact]
    [Trait("Req", "ORG-07")]
    public async Task An_employee_cannot_change_the_settings()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var sam = await AuthedClient.ForAsync(await org.AddPersonAsync(Ct), Ct);

        using var response = await sam.PutAsJsonAsync(Settings, Body(name: "Mine"), Ct);

        await Problems.AssertAsync(response, HttpStatusCode.Forbidden, "common.forbidden");
    }

    private static object Body(
        string name = "Acme",
        string currency = "USD",
        string prefix = "EMP-"
    ) =>
        new
        {
            name,
            timeZone = TestOrganization.TimeZone,
            currency,
            employeeNumberPrefix = prefix,
        };

    private static Task<List<string>> LogoNamesAsync(TestOrganization org) =>
        org.ReadAsync(db =>
            db.Set<StoredFile>()
                .Where(f => f.OwnerKind == FileOwnerKind.OrganizationLogo)
                .Select(f => f.FileName)
                .ToListAsync(Ct)
        );

    private static async Task<List<(string, string?, string?)>> ChangesAsync(TestOrganization org)
    {
        var events = await org.ReadAsync(db =>
            db.Set<AuditEvent>()
                .Where(e => e.EntityId == org.Id && e.Action == "organization.updated")
                .Select(e => e.Changes)
                .ToListAsync(Ct)
        );
        return
        [
            .. events
                .OfType<string>()
                .SelectMany(json => JsonElement.Parse(json).EnumerateArray())
                .Select(c =>
                    (
                        c.GetProperty("field").GetString()!,
                        c.GetProperty("from").GetString(),
                        c.GetProperty("to").GetString()
                    )
                ),
        ];
    }
}
