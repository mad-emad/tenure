using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Features.Praise.Domain;

namespace Tenure.Api.Features.Praise;

public sealed record PraiseCapabilities(bool Delete);

public sealed record PraiseItem(
    Guid Id,
    Guid GiverId,
    string GiverName,
    string GiverJobTitle,
    string? GiverPictureUrl,
    Guid RecipientId,
    string RecipientName,
    string RecipientJobTitle,
    string? RecipientPictureUrl,
    PraiseBadge Badge,
    string Message,
    DateTimeOffset CreatedAt,
    PraiseCapabilities Can
)
{
    internal sealed record PersonInfo(string Name, string JobTitle, string? PictureUrl);

    internal static async Task<PraiseItem> LoadOneAsync(
        AppDbContext db,
        Access access,
        CurrentUser user,
        Domain.Praise praise,
        CancellationToken ct
    )
    {
        var items = await HydrateAsync(db, [praise], user.EmployeeId, access.IsAdmin, ct);
        return items[0];
    }

    internal static async Task<List<PraiseItem>> HydrateAsync(
        AppDbContext db,
        IReadOnlyList<Domain.Praise> rows,
        Guid me,
        bool isAdmin,
        CancellationToken ct
    )
    {
        if (rows.Count == 0)
        {
            return [];
        }

        var personIds = rows.SelectMany(p => new[] { p.GiverId, p.RecipientId })
            .Distinct()
            .ToList();
        var people = await LoadPeopleAsync(db, personIds, ct);

        return
        [
            .. rows.Select(p =>
            {
                var giver = people[p.GiverId];
                var recipient = people[p.RecipientId];
                return new PraiseItem(
                    p.Id,
                    p.GiverId,
                    giver.Name,
                    giver.JobTitle,
                    giver.PictureUrl,
                    p.RecipientId,
                    recipient.Name,
                    recipient.JobTitle,
                    recipient.PictureUrl,
                    p.Badge,
                    p.Message,
                    p.CreatedAt,
                    new PraiseCapabilities(PraiseRules.CanDelete(p.GiverId, me, isAdmin))
                );
            }),
        ];
    }

    private static async Task<Dictionary<Guid, PersonInfo>> LoadPeopleAsync(
        AppDbContext db,
        List<Guid> personIds,
        CancellationToken ct
    )
    {
        var rows = await db.Set<Employee>()
            .AsNoTracking()
            .Where(e => personIds.Contains(e.Id))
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
            r => new PersonInfo(
                r.Name,
                r.JobTitle,
                r.PictureFileId is { } pic ? $"/api/v1/files/{pic}" : null
            )
        );
    }
}
