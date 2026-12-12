using System.Net;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Documents;

/// <summary>Document types, folders and the library (02-rules/documents.md DOC-01 to DOC-06, DOC-50 to DOC-53).</summary>
[Trait("Kind", "Integration")]
public sealed class DocumentSettingsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private const string Folders = "/api/v1/document-folders";
    private const string Types = "/api/v1/document-types";
    private const string Library = "/api/v1/organization-documents";

    [Fact]
    [Trait("Req", "DOC-06")]
    [Trait("Req", "DOC-42")]
    public async Task Employees_read_types_without_counts_of_other_peoples_documents()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct, "Sam Staff");
        var type = await org.AddDocumentTypeAsync("Work permit");
        await org.AddDocumentAsync(sam, type, 1);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var employee = await AuthedClient.ForAsync(sam, Ct);

        var list = await (await admin.GetAsync(Types, Ct)).BodyAsync();
        Assert.Equal(1, list.GetProperty("items")[0].GetProperty("documentCount").GetInt32());
        await Problems.AssertAsync(
            await employee.GetAsync(Types, Ct),
            HttpStatusCode.Forbidden,
            "common.forbidden"
        );
        var one = await (await employee.GetAsync($"{Types}/{type.Id}", Ct)).BodyAsync();
        Assert.Equal("Work permit", one.GetProperty("name").GetString());
        Assert.False(one.TryGetProperty("documentCount", out _));
        var options = await (await employee.GetAsync($"{Types}/options", Ct)).BodyAsync();
        Assert.False(options[0].TryGetProperty("documentCount", out _));
    }

    [Fact]
    [Trait("Req", "X-45")]
    public async Task A_folder_edit_records_the_changed_fields_and_an_unchanged_save_records_nothing()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var folder = await (
            await admin.PostAsJsonAsync(Folders, new { kind = "employee", name = "Identity" }, Ct)
        ).BodyAsync(HttpStatusCode.Created);
        var url = $"{Folders}/{folder.GetProperty("id").GetGuid()}";

        await (await admin.PutAsJsonAsync(url, new { name = "Identity" }, Ct)).BodyAsync();
        await (await admin.PutAsJsonAsync(url, new { name = "Identity papers" }, Ct)).BodyAsync();

        Assert.Equal(["name"], await UpdatedFieldsAsync(org, folder.GetProperty("id").GetGuid()));
    }

    [Fact]
    [Trait("Req", "X-45")]
    public async Task A_library_edit_records_the_changed_fields_and_an_unchanged_save_records_nothing()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var folder = (
            await (
                await admin.PostAsJsonAsync(
                    Folders,
                    new { kind = "organization", name = "Policies" },
                    Ct
                )
            ).BodyAsync(HttpStatusCode.Created)
        )
            .GetProperty("id")
            .GetGuid();
        using var form = new MultipartFormDataContent
        {
            { new StringContent(folder.ToString()), "documentFolderId" },
            { new StringContent("Handbook"), "name" },
            { new StringContent("sample/handbook.pdf"), "sampleKey" },
        };
        var id = (
            await (await admin.PostAsync(Library, form, Ct)).BodyAsync(HttpStatusCode.Created)
        )
            .GetProperty("id")
            .GetGuid();
        var same = new { documentFolderId = folder, name = "Handbook" };
        var changed = new
        {
            documentFolderId = folder,
            name = "Staff handbook",
            expiresOn = org
                .Today.AddYears(1)
                .ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
        };

        await (await admin.PutAsJsonAsync($"{Library}/{id}", same, Ct)).BodyAsync();
        await (await admin.PutAsJsonAsync($"{Library}/{id}", changed, Ct)).BodyAsync();

        Assert.Equal(["name", "expiresOn"], await UpdatedFieldsAsync(org, id));
    }

    // The fields of each "updated" audit event of the record, in order (ACT-01).
    private static async Task<List<string>> UpdatedFieldsAsync(TestOrganization org, Guid id)
    {
        var events = await org.ReadAsync(db =>
            db.Set<AuditEvent>()
                .Where(e => e.EntityId == id && e.Action.EndsWith(".updated"))
                .Select(e => e.Changes)
                .ToListAsync(Ct)
        );
        var changes = Assert.Single(events);
        Assert.NotNull(changes);
        return
        [
            .. System
                .Text.Json.JsonElement.Parse(changes)
                .EnumerateArray()
                .Select(change => change.GetProperty("field").GetString()!),
        ];
    }
}
