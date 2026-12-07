using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Files;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Organization;

/// <summary>
/// The About page: its texts, milestones, board members and images (02-rules/organization.md
/// ORG-40 to ORG-44). Who may call each endpoint is proven for every caller by
/// <see cref="OrganizationAccessMatrix"/>.
/// </summary>
[Trait("Kind", "Integration")]
public sealed class AboutEndpointsTests(TestHost host)
{
    private const string About = "/api/v1/about";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "ORG-40")]
    [Trait("Req", "ORG-41")]
    public async Task Admin_writes_the_texts_and_anyone_signed_in_reads_them()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var sam = await AuthedClient.ForAsync(await org.AddPersonAsync(Ct), Ct);

        using var response = await admin.PutAsJsonAsync(
            About,
            new
            {
                heroText = " We build things. ",
                missionText = "Help small teams.",
                valuesText = "Care\nCandour",
            },
            Ct
        );
        var page = await sam.GetFromJsonAsync<JsonElement>(About, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("We build things.", page.GetProperty("heroText").GetString());
        Assert.Equal("Help small teams.", page.GetProperty("missionText").GetString());
        Assert.Equal("Care\nCandour", page.GetProperty("valuesText").GetString());
        Assert.Equal(
            ["heroText", "missionText", "valuesText"],
            await ChangedFieldsAsync(org, org.Id, "organization.updated")
        );
    }

    [Fact]
    [Trait("Req", "ORG-41")]
    public async Task A_hero_text_over_2000_characters_is_a_validation_error()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.PutAsJsonAsync(
            About,
            new { heroText = new string('a', 2001) },
            Ct
        );

        var problem = await Problems.AssertAsync(
            response,
            HttpStatusCode.BadRequest,
            "common.validation_failed"
        );
        Assert.True(problem.GetProperty("errors").TryGetProperty("heroText", out _));
    }

    [Fact]
    [Trait("Req", "ORG-40")]
    public async Task An_employee_cannot_edit_the_about_page()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var sam = await AuthedClient.ForAsync(await org.AddPersonAsync(Ct), Ct);

        using var texts = await sam.PutAsJsonAsync(About, new { heroText = "Mine" }, Ct);
        using var milestone = await sam.PostAsJsonAsync(
            $"{About}/milestones",
            new { year = 2020, title = "Mine" },
            Ct
        );

        await Problems.AssertAsync(texts, HttpStatusCode.Forbidden, "common.forbidden");
        await Problems.AssertAsync(milestone, HttpStatusCode.Forbidden, "common.forbidden");
    }

    [Fact]
    [Trait("Req", "ORG-42")]
    public async Task Milestones_are_listed_by_year_then_title()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        foreach (var (year, title) in new[] { (2021, "Zeta"), (2019, "First"), (2021, "Alpha") })
        {
            using var created = await admin.PostAsJsonAsync(
                $"{About}/milestones",
                new { year, title },
                Ct
            );
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        }

        var page = await admin.GetFromJsonAsync<JsonElement>(About, Ct);

        Assert.Equal(
            ["2019 First", "2021 Alpha", "2021 Zeta"],
            page.GetProperty("milestones")
                .EnumerateArray()
                .Select(m =>
                    $"{m.GetProperty("year").GetInt32()} {m.GetProperty("title").GetString()}"
                ),
            StringComparer.Ordinal
        );
    }

    [Fact]
    [Trait("Req", "ORG-42")]
    public async Task A_milestone_year_runs_from_1800_to_next_year()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var next = org.Today.Year + 1;

        using var first = await PostMilestoneAsync(admin, 1800);
        using var last = await PostMilestoneAsync(admin, next);
        using var tooEarly = await PostMilestoneAsync(admin, 1799);
        using var tooLate = await PostMilestoneAsync(admin, next + 1);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, last.StatusCode);
        foreach (var refused in new[] { tooEarly, tooLate })
        {
            var problem = await Problems.AssertAsync(
                refused,
                HttpStatusCode.BadRequest,
                "common.validation_failed"
            );
            Assert.True(problem.GetProperty("errors").TryGetProperty("year", out _));
        }
    }

    [Fact]
    [Trait("Req", "ORG-42")]
    [Trait("Req", "ORG-44")]
    public async Task Admin_edits_and_deletes_a_milestone_with_its_image()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var created = await PostMilestoneAsync(admin, 2020);
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>(Ct))
            .GetProperty("id")
            .GetGuid();

        using var edited = await admin.PutAsJsonAsync(
            $"{About}/milestones/{id}",
            new
            {
                year = 2020,
                title = "Renamed",
                description = "More words.",
            },
            Ct
        );
        // Read before the image is added, which records its own change.
        var edits = await ChangedFieldsAsync(org, id, "milestone.updated");
        using var image = await admin.PutAsync(
            $"{About}/milestones/{id}/image",
            ImageForms.Picture("launch.png"),
            Ct
        );
        using var deleted = await admin.DeleteAsync($"{About}/milestones/{id}", Ct);
        using var again = await admin.DeleteAsync($"{About}/milestones/{id}", Ct);

        Assert.Equal(HttpStatusCode.OK, edited.StatusCode);
        Assert.Equal(["title", "description"], edits, StringComparer.Ordinal);
        var withImage = await image.Content.ReadFromJsonAsync<JsonElement>(Ct);
        Assert.StartsWith(
            "/api/v1/files/",
            withImage.GetProperty("imageUrl").GetString(),
            StringComparison.Ordinal
        );
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        await Problems.AssertAsync(again, HttpStatusCode.NotFound, "common.not_found");
        Assert.Equal(0, await FilesOfAsync(org, id));
    }

    [Fact]
    [Trait("Req", "ORG-43")]
    public async Task Board_members_are_listed_by_role_order_then_name()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        foreach (
            var (name, role) in new[]
            {
                ("Zed Member", "member"),
                ("Amy Member", "member"),
                ("Gus Manager", "generalManager"),
                ("Cai Chief", "ceo"),
                ("Val Vice", "viceChairman"),
                ("Cho Chair", "chairman"),
            }
        )
        {
            using var created = await admin.PostAsJsonAsync(
                $"{About}/board-members",
                new { name, role },
                Ct
            );
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        }

        var page = await admin.GetFromJsonAsync<JsonElement>(About, Ct);

        Assert.Equal(
            ["Cho Chair", "Val Vice", "Cai Chief", "Gus Manager", "Amy Member", "Zed Member"],
            page.GetProperty("boardMembers")
                .EnumerateArray()
                .Select(b => b.GetProperty("name").GetString()),
            StringComparer.Ordinal
        );
    }

    [Theory]
    [Trait("Req", "ORG-43")]
    [InlineData("", "member", "common.validation_failed")]
    [InlineData("Ann", "treasurer", "common.malformed_request")]
    public async Task A_board_member_needs_a_name_and_a_known_role(
        string name,
        string role,
        string code
    )
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.PostAsJsonAsync(
            $"{About}/board-members",
            new { name, role },
            Ct
        );

        // A role outside the list does not parse, so the body itself is refused.
        await Problems.AssertAsync(response, HttpStatusCode.BadRequest, code);
    }

    [Fact]
    [Trait("Req", "ORG-43")]
    [Trait("Req", "ORG-44")]
    public async Task Admin_edits_and_deletes_a_board_member_with_their_picture()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var created = await admin.PostAsJsonAsync(
            $"{About}/board-members",
            new { name = "Ann Board", role = "member" },
            Ct
        );
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>(Ct))
            .GetProperty("id")
            .GetGuid();

        using var edited = await admin.PutAsJsonAsync(
            $"{About}/board-members/{id}",
            new { name = "Ann Board", role = "chairman" },
            Ct
        );
        var edits = await ChangedFieldsAsync(org, id, "board-member.updated");
        using var picture = await admin.PutAsync(
            $"{About}/board-members/{id}/picture",
            ImageForms.Picture("ann.png"),
            Ct
        );
        using var deleted = await admin.DeleteAsync($"{About}/board-members/{id}", Ct);

        var member = await edited.Content.ReadFromJsonAsync<JsonElement>(Ct);
        Assert.Equal("chairman", member.GetProperty("role").GetString());
        Assert.Equal(["role"], edits, StringComparer.Ordinal);
        Assert.Equal(HttpStatusCode.OK, picture.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(0, await FilesOfAsync(org, id));
    }

    [Fact]
    [Trait("Req", "ORG-41")]
    public async Task Admin_uploads_and_removes_the_hero_image()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var uploaded = await admin.PutAsync(
            $"{About}/hero-image",
            ImageForms.Picture("hero.png"),
            Ct
        );
        using var removed = await admin.DeleteAsync($"{About}/hero-image", Ct);
        var page = await admin.GetFromJsonAsync<JsonElement>(About, Ct);

        var withImage = await uploaded.Content.ReadFromJsonAsync<JsonElement>(Ct);
        Assert.StartsWith(
            "/api/v1/files/",
            withImage.GetProperty("heroImageUrl").GetString(),
            StringComparison.Ordinal
        );
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.Equal(JsonValueKind.Null, page.GetProperty("heroImageUrl").ValueKind);
        Assert.Equal(0, await FilesOfAsync(org, org.Id));
    }

    private static Task<HttpResponseMessage> PostMilestoneAsync(HttpClient client, int year) =>
        client.PostAsJsonAsync($"{About}/milestones", new { year, title = $"Year {year}" }, Ct);

    private static Task<int> FilesOfAsync(TestOrganization org, Guid owner) =>
        org.ReadAsync(db => db.Set<StoredFile>().CountAsync(f => f.OwnerId == owner, Ct));

    private static async Task<List<string>> ChangedFieldsAsync(
        TestOrganization org,
        Guid entityId,
        string action
    )
    {
        var changes = await org.ReadAsync(db =>
            db.Set<AuditEvent>()
                .Where(e => e.EntityId == entityId && e.Action == action)
                .Select(e => e.Changes)
                .SingleAsync(Ct)
        );
        return
        [
            .. JsonElement
                .Parse(changes!)
                .EnumerateArray()
                .Select(c => c.GetProperty("field").GetString()!),
        ];
    }
}
