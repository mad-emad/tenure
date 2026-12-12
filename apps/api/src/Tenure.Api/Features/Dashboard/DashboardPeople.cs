using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Dashboard;

/// <summary>A person on a card: the directory-card fields a card shows (04-security.md AUTHZ-29).</summary>
public sealed record PersonCard(Guid Id, string Name, string JobTitle, string? PictureUrl);

/// <summary>Loads the people the cards show, with their pictures, in one query.</summary>
internal static class DashboardPeople
{
    public static async Task<Dictionary<Guid, PersonCard>> CardsAsync(
        AppDbContext db,
        IReadOnlyCollection<Guid> ids,
        CancellationToken ct
    )
    {
        if (ids.Count == 0)
        {
            return [];
        }

        var rows = await db.Set<Employee>()
            .AsNoTracking()
            .Where(e => ids.Contains(e.Id))
            .Select(e => new
            {
                e.Id,
                e.Name,
                e.JobTitle,
                PictureFileId = db.Set<StoredFile>()
                    .Where(f => f.OwnerKind == FileOwnerKind.EmployeePicture && f.OwnerId == e.Id)
                    .Select(f => (Guid?)f.Id)
                    .FirstOrDefault(),
            })
            .ToListAsync(ct);
        return rows.ToDictionary(
            r => r.Id,
            r => new PersonCard(
                r.Id,
                r.Name,
                r.JobTitle,
                r.PictureFileId is { } file ? FileUrl(file) : null
            )
        );
    }

    private static string FileUrl(Guid fileId) => $"/api/v1/files/{fileId}";
}
