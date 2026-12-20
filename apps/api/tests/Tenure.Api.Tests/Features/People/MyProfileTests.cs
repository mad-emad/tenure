using System.Net;
using System.Net.Http.Headers;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Features.People.Employees;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.People;

/// <summary>What a person changes on their own profile (02-rules/people.md PPL-03).</summary>
[Trait("Kind", "Integration")]
public sealed class MyProfileTests(TestHost host)
{
    private const string Profile = "/api/v1/me/profile";

    // The eight-byte PNG signature and a little more, enough for the content check.
    private static readonly byte[] Png =
    [
        0x89,
        0x50,
        0x4E,
        0x47,
        0x0D,
        0x0A,
        0x1A,
        0x0A,
        0,
        0,
        0,
        0x0D,
        0x49,
        0x48,
        0x44,
        0x52,
    ];

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "PPL-03")]
    public async Task A_person_changes_only_their_contact_fields_and_the_values_stay_private()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct);
        using var client = await AuthedClient.ForAsync(sam, Ct);

        using var updated = await client.PutAsJsonAsync(
            Profile,
            new
            {
                phone = "+1 202 555 0199",
                address = "1 Example Street",
                emergencyContactName = "Pat Staff",
            },
            Ct
        );
        using var read = await client.GetAsync(Profile, Ct);

        Assert.Equal(HttpStatusCode.NoContent, updated.StatusCode);
        var profile = await read.BodyAsync<GetEmployeeProfile.Response>();
        Assert.Equal(
            ("+1 202 555 0199", "1 Example Street", "Pat Staff", "Sam Staff"),
            (profile.Phone, profile.Address, profile.EmergencyContactName, profile.Name)
        );
        var changes = Assert.Single(
            await org.ReadAsync(db =>
                db.Set<AuditEvent>()
                    .Where(e => e.EntityId == sam.Id && e.Action == "employee.updated")
                    .Select(e => e.Changes)
                    .ToListAsync(Ct)
            )
        );
        Assert.Contains("phone", changes, StringComparison.Ordinal);
        Assert.DoesNotContain("Example Street", changes, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("Req", "PPL-03")]
    public async Task A_person_clears_their_personal_email_with_an_empty_value()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct);
        using var client = await AuthedClient.ForAsync(sam, Ct);
        using var set = await client.PutAsJsonAsync(
            Profile,
            new { personalEmail = "sam@example.com" },
            Ct
        );

        using var cleared = await client.PutAsJsonAsync(Profile, new { personalEmail = "" }, Ct);

        Assert.Equal(
            (HttpStatusCode.NoContent, HttpStatusCode.NoContent),
            (set.StatusCode, cleared.StatusCode)
        );
        Assert.Equal("", (await org.EmployeeAsync(sam.Id)).PersonalEmail);
    }

    [Fact]
    [Trait("Req", "PPL-02")]
    public async Task A_phone_with_letters_is_refused()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var client = await AuthedClient.ForAsync(await org.AddPersonAsync(Ct), Ct);

        using var response = await client.PutAsJsonAsync(Profile, new { phone = "call me" }, Ct);

        await Problems.AssertAsync(response, HttpStatusCode.BadRequest, "common.validation_failed");
    }

    [Fact]
    [Trait("Req", "PPL-03")]
    public async Task A_person_sets_and_removes_their_own_picture()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct);
        using var client = await AuthedClient.ForAsync(sam, Ct);
        using var content = new MultipartFormDataContent();
        var file = new ByteArrayContent(Png);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        content.Add(file, "file", "me.png");

        using var set = await client.PutAsync($"{Profile}/picture", content, Ct);
        var withPicture = await (
            await client.GetAsync(Profile, Ct)
        ).BodyAsync<GetEmployeeProfile.Response>();
        using var removed = await client.DeleteAsync($"{Profile}/picture", Ct);
        var without = await (
            await client.GetAsync(Profile, Ct)
        ).BodyAsync<GetEmployeeProfile.Response>();

        Assert.Equal(HttpStatusCode.OK, set.StatusCode);
        Assert.StartsWith("/api/v1/files/", withPicture.PictureUrl, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.Null(without.PictureUrl);
    }
}
