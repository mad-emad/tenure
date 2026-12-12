using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Features.Announcements.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Announcements;

internal static class AnnouncementBuilders
{
    public static async Task<Guid> AddDepartmentAsync(
        this TestOrganization org,
        string name,
        CancellationToken ct
    )
    {
        var department = new Department(name, "");
        await org.WriteAsync(
            (_, db) =>
            {
                db.Add(department);
                return Task.CompletedTask;
            },
            ct
        );
        return department.Id;
    }

    public static async Task<Guid> AddCompanyAsync(
        this TestOrganization org,
        string name,
        CancellationToken ct
    )
    {
        var company = new Company(name, name);
        await org.WriteAsync(
            (_, db) =>
            {
                db.Add(company);
                return Task.CompletedTask;
            },
            ct
        );
        return company.Id;
    }

    public static Task AssignDepartmentAsync(
        this TestOrganization org,
        Guid employeeId,
        Guid? departmentId,
        CancellationToken ct
    ) =>
        org.WriteAsync(
            async (_, db) =>
            {
                var employee = await db.Set<Employee>().SingleAsync(e => e.Id == employeeId, ct);
                employee.AssignDepartment(departmentId);
            },
            ct
        );

    public static async Task<Guid> AddAnnouncementAsync(
        this TestOrganization org,
        Guid authorId,
        string title,
        string body,
        AudienceScope scope = AudienceScope.Everyone,
        Guid[]? audienceIds = null,
        DateTimeOffset? backdatedCreatedAt = null,
        CancellationToken ct = default
    )
    {
        var post = new Announcement(authorId, title, body, scope, audienceIds ?? []);
        await org.WriteAsync(
            (_, db) =>
            {
                db.Add(post);
                return Task.CompletedTask;
            },
            ct
        );
        if (backdatedCreatedAt is { } at)
        {
            await org.WriteAsync(
                async (_, db) =>
                {
                    var tracked = await db.Set<Announcement>()
                        .SingleAsync(a => a.Id == post.Id, ct);
                    db.Entry(tracked).Property(a => a.CreatedAt).CurrentValue = at;
                },
                ct
            );
        }

        return post.Id;
    }

    /// <summary>Adds comments by one author, top-level or as replies to <paramref name="parentId"/>.</summary>
    public static async Task<IReadOnlyList<Guid>> AddCommentsAsync(
        this TestOrganization org,
        Guid announcementId,
        Guid authorId,
        int count,
        Guid? parentId = null,
        CancellationToken ct = default
    )
    {
        var comments = Enumerable
            .Range(1, count)
            .Select(i => new AnnouncementComment(announcementId, parentId, authorId, $"Note {i}"))
            .ToList();
        await org.WriteAsync(
            (_, db) =>
            {
                db.AddRange(comments);
                return Task.CompletedTask;
            },
            ct
        );
        return [.. comments.Select(c => c.Id)];
    }

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public static async Task<T> BodyAsync<T>(this HttpResponseMessage response) =>
        (
            await response.Content.ReadFromJsonAsync<T>(
                JsonOptions,
                TestContext.Current.CancellationToken
            )
        )!;

    public static async Task<T> GetJsonAsync<T>(this HttpClient client, string url) =>
        (
            await client.GetFromJsonAsync<T>(
                url,
                JsonOptions,
                TestContext.Current.CancellationToken
            )
        )!;

    public static MultipartFormDataContent PdfForm(string name = "handout.pdf")
    {
        var bytes = "%PDF-1.4\n%sample\n"u8.ToArray();
        var content = new ByteArrayContent(bytes);
        content.Headers.ContentType = new("application/pdf");
        return new MultipartFormDataContent { { content, "file", name } };
    }
}
