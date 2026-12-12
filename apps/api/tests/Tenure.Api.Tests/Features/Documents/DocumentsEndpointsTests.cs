using System.Net;
using System.Text.Json;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Documents;

[Trait("Kind", "Integration")]
public sealed class DocumentsEndpointsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private const string Folders = "/api/v1/document-folders";
    private const string Types = "/api/v1/document-types";
    private const string Documents = "/api/v1/employee-documents";
    private const string Library = "/api/v1/organization-documents";

    private static async Task<JsonElement> BodyAsync(
        HttpResponseMessage response,
        HttpStatusCode status = HttpStatusCode.OK
    )
    {
        using (response)
        {
            Assert.Equal(status, response.StatusCode);
            return await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        }
    }

    private static async Task<Guid> FolderAsync(HttpClient admin, string kind)
    {
        var folder = await BodyAsync(
            await admin.PostAsJsonAsync(Folders, new { kind, name = "Records" }, Ct),
            HttpStatusCode.Created
        );
        return folder.GetProperty("id").GetGuid();
    }

    private static async Task<HttpResponseMessage> UploadAsync(
        HttpClient client,
        Guid type,
        Guid? owner = null,
        string? values = null,
        string? expiry = null
    )
    {
        using var form = new MultipartFormDataContent
        {
            { new StringContent(type.ToString()), "documentTypeId" },
            { new StringContent("sample/contract.pdf"), "sampleKey" },
        };
        if (owner is { } employee)
            form.Add(new StringContent(employee.ToString()), "employeeId");
        if (values is not null)
            form.Add(new StringContent(values), "fieldValues");
        if (expiry is not null)
            form.Add(new StringContent(expiry), "expiresOn");
        return await client.PostAsync(Documents, form, Ct);
    }

    [Fact]
    [Trait("Req", "DOC-20")]
    [Trait("Req", "DOC-25")]
    [Trait("Req", "DOC-42")]
    public async Task Verification_protects_files_and_prevents_a_second_decision()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var lead = await org.AddPersonAsync(Ct, "Morgan Lead");
        var person = await org.AddPersonAsync(Ct, "Lina Reed", manager: lead);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var manager = await AuthedClient.ForAsync(lead, Ct);
        using var self = await AuthedClient.ForAsync(person, Ct);
        var folder = await FolderAsync(admin, "employee");
        var type = await BodyAsync(
            await admin.PostAsJsonAsync(
                Types,
                new
                {
                    documentFolderId = folder,
                    name = "Contract",
                    isMandatory = true,
                },
                Ct
            ),
            HttpStatusCode.Created
        );
        var typeId = type.GetProperty("id").GetGuid();
        var doc = await BodyAsync(await UploadAsync(self, typeId), HttpStatusCode.Created);
        var url = $"{Documents}/{doc.GetProperty("id").GetGuid()}";
        var file = doc.GetProperty("file").GetProperty("url").GetString();
        Assert.Equal("waiting", doc.GetProperty("status").GetString());
        using var duplicate = await UploadAsync(admin, typeId, person.Id);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        using var forbidden = await UploadAsync(manager, typeId, person.Id);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        using var blocked = await manager.GetAsync(url, Ct);
        Assert.Equal(HttpStatusCode.Forbidden, blocked.StatusCode);
        using var noDownload = await manager.GetAsync(file, Ct);
        Assert.False(noDownload.IsSuccessStatusCode);
        using var download = await self.GetAsync(file, Ct);
        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        var verified = await BodyAsync(await admin.PostAsync(url + "/verify", null, Ct));
        Assert.Equal("verified", verified.GetProperty("status").GetString());
        using var again = await admin.PostAsJsonAsync(url + "/reject", new { reason = "Late" }, Ct);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        // The owner never deletes a verified document; it was decided, so it is a conflict (X-43).
        await Problems.AssertAsync(
            await self.DeleteAsync(url, Ct),
            HttpStatusCode.Conflict,
            "common.state_changed"
        );
        using var deleted = await admin.DeleteAsync(url, Ct);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        using var gone = await self.GetAsync(file, Ct);
        Assert.Equal(HttpStatusCode.NotFound, gone.StatusCode);
    }

    [Fact]
    [Trait("Req", "DOC-11")]
    [Trait("Req", "DOC-14")]
    public async Task Required_fields_expiry_and_renewals_follow_the_latest_document()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var type = await PassportAsync(admin);
        var typeId = type.GetProperty("id").GetGuid();
        var fieldId = type.GetProperty("fields")[0].GetProperty("id").GetGuid();
        var values = JsonSerializer.Serialize(
            new[] { new { documentTypeFieldId = fieldId, value = "SAMPLE" } }
        );
        using var missing = await UploadAsync(
            admin,
            typeId,
            expiry: $"{org.Today.AddDays(1):yyyy-MM-dd}"
        );
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        using var today = await UploadAsync(
            admin,
            typeId,
            values: values,
            expiry: $"{org.Today:yyyy-MM-dd}"
        );
        Assert.Equal(HttpStatusCode.BadRequest, today.StatusCode);
        foreach (var days in new[] { 30, 31 })
        {
            var doc = await BodyAsync(
                await UploadAsync(
                    admin,
                    typeId,
                    values: values,
                    expiry: $"{org.Today.AddDays(days):yyyy-MM-dd}"
                ),
                HttpStatusCode.Created
            );
            Assert.Equal("verified", doc.GetProperty("status").GetString());
            Assert.Equal(days == 30 ? "expiring" : "valid", doc.GetProperty("expiry").GetString());
        }
        var summary = await BodyAsync(await admin.GetAsync("/api/v1/me/documents", Ct));
        Assert.Equal(2, summary[0].GetProperty("history").GetArrayLength());
        var expiring = await BodyAsync(await admin.GetAsync(Documents + "?tab=expiring", Ct));
        Assert.Equal(0, expiring.GetProperty("total").GetInt32());
    }

    [Fact]
    [Trait("Req", "DOC-51")]
    [Trait("Req", "DOC-52")]
    public async Task Library_requires_a_file_and_an_organization_folder()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var employee = await AuthedClient.ForAsync(await org.AddPersonAsync(Ct), Ct);
        var folder = await FolderAsync(admin, "organization");
        using var form = new MultipartFormDataContent
        {
            { new StringContent(folder.ToString()), "documentFolderId" },
            { new StringContent("Handbook"), "name" },
            { new StringContent("sample/handbook.pdf"), "sampleKey" },
        };
        var doc = await BodyAsync(await admin.PostAsync(Library, form, Ct), HttpStatusCode.Created);
        var url = $"{Library}/{doc.GetProperty("id").GetGuid()}";
        var list = await BodyAsync(await employee.GetAsync(Library + "?q=hand", Ct));
        var file = list.GetProperty("items")[0].GetProperty("files")[0];
        using var download = await employee.GetAsync(file.GetProperty("url").GetString(), Ct);
        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        using var last = await admin.DeleteAsync(
            $"{url}/files/{file.GetProperty("id").GetGuid()}",
            Ct
        );
        Assert.Equal(HttpStatusCode.Conflict, last.StatusCode);
        using var moved = await admin.PutAsJsonAsync(
            url,
            new { documentFolderId = await FolderAsync(admin, "employee"), name = "Handbook" },
            Ct
        );
        Assert.Equal(HttpStatusCode.BadRequest, moved.StatusCode);
        using var delete = await admin.DeleteAsync(url, Ct);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
    }

    private static async Task<JsonElement> PassportAsync(HttpClient admin)
    {
        var folder = await FolderAsync(admin, "employee");
        var type = await BodyAsync(
            await admin.PostAsJsonAsync(
                Types,
                new
                {
                    documentFolderId = folder,
                    name = "Passport",
                    isMandatory = true,
                    hasExpiry = true,
                    requiresVerification = false,
                    fields = new[]
                    {
                        new
                        {
                            name = "Number",
                            fieldType = "text",
                            isMandatory = true,
                        },
                    },
                },
                Ct
            ),
            HttpStatusCode.Created
        );
        return type;
    }
}
