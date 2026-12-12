using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Features.Documents.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Documents;

/// <summary>Document folders, types and uploads for the Documents tests.</summary>
internal static class DocumentBuilders
{
    public const string EmployeeDocuments = "/api/v1/employee-documents";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>An employee document type in a folder of its own, with optional custom fields.</summary>
    public static async Task<DocumentType> AddDocumentTypeAsync(
        this TestOrganization org,
        string name = "Passport",
        bool mandatory = false,
        bool requiresVerification = true,
        bool hasExpiry = false,
        params (string Name, CustomFieldType Type, bool Mandatory)[] fields
    )
    {
        var folder = new DocumentFolder(DocumentFolderKind.Employee, $"{name} folder", "");
        var type = new DocumentType(folder.Id, name, "");
        type.Change(folder, name, "", mandatory, false, requiresVerification, hasExpiry);
        await org.WriteAsync(
            (_, db) =>
            {
                db.AddRange(folder, type);
                for (var i = 0; i < fields.Length; i++)
                {
                    db.Add(
                        new DocumentTypeField(
                            type.Id,
                            fields[i].Name,
                            fields[i].Type,
                            fields[i].Mandatory,
                            i
                        )
                    );
                }

                return Task.CompletedTask;
            },
            Ct
        );
        return type;
    }

    /// <summary>
    /// A document written straight to the database, for states an upload cannot reach (an expiry
    /// date that has passed), uploaded <paramref name="daysAgo"/> days ago: the latest upload of a
    /// type is the person's current document (DOC-31).
    /// </summary>
    public static async Task<Guid> AddDocumentAsync(
        this TestOrganization org,
        TestPerson owner,
        DocumentType type,
        int daysAgo,
        EmployeeDocumentStatus status = EmployeeDocumentStatus.Verified,
        DateOnly? expiresOn = null
    )
    {
        var doc = new EmployeeDocument(owner.Id, type.Id, expiresOn);
        var at = org.Api.Clock.GetUtcNow();
        switch (status)
        {
            case EmployeeDocumentStatus.Verified:
                doc.VerifyAutomatically(at);
                break;
            case EmployeeDocumentStatus.Rejected:
                doc.Reject(org.Admin.Id, at, "Unreadable scan");
                break;
        }

        await org.WriteAsync(
            (_, db) =>
            {
                db.Add(doc);
                return Task.CompletedTask;
            },
            Ct
        );
        await org.WriteAsync(
            async (_, db) =>
            {
                var tracked = await db.Set<EmployeeDocument>().SingleAsync(d => d.Id == doc.Id, Ct);
                db.Entry(tracked).Property(d => d.CreatedAt).CurrentValue = at.AddDays(-daysAgo);
            },
            Ct
        );
        return doc.Id;
    }

    /// <summary>Uploads a document with a built-in sample file, as the upload form does.</summary>
    public static async Task<HttpResponseMessage> UploadAsync(
        this HttpClient client,
        Guid type,
        Guid? owner = null,
        object[]? values = null,
        DateOnly? expiresOn = null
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
            form.Add(new StringContent(JsonSerializer.Serialize(values)), "fieldValues");
        if (expiresOn is { } date)
            form.Add(
                new StringContent(date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
                "expiresOn"
            );
        return await client.PostAsync(EmployeeDocuments, form, Ct);
    }

    public static async Task<JsonElement> BodyAsync(
        this HttpResponseMessage response,
        System.Net.HttpStatusCode status = System.Net.HttpStatusCode.OK
    )
    {
        using (response)
        {
            var text = await response.Content.ReadAsStringAsync(Ct);
            Assert.True(
                response.StatusCode == status,
                $"Expected {(int)status}, got {(int)response.StatusCode}: {text}"
            );
            return JsonElement.Parse(text);
        }
    }
}
