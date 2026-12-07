using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Organization.About;

/// <summary>A milestone of the About page (ORG-42).</summary>
public sealed record MilestoneResponse(
    Guid Id,
    int Year,
    string Title,
    string Description,
    string? ImageUrl
)
{
    public static MilestoneResponse From(Milestone m, Guid? imageId) =>
        new(m.Id, m.Year, m.Title, m.Description, OrganizationImages.Url(imageId));
}

/// <summary>A board member of the About page (ORG-43).</summary>
public sealed record BoardMemberResponse(
    Guid Id,
    string Name,
    BoardMemberRole Role,
    string? PictureUrl
)
{
    public static BoardMemberResponse From(BoardMember b, Guid? pictureId) =>
        new(b.Id, b.Name, b.Role, OrganizationImages.Url(pictureId));
}

/// <summary>
/// The whole About page, in the order it is shown (ORG-40): the hero image and text, the mission,
/// the values, the milestones by year then title (ORG-42) and the board members by role order
/// then name (ORG-43). There is no limit on milestones, so the page shows them all.
/// </summary>
public sealed record AboutResponse(
    string HeroText,
    string MissionText,
    string ValuesText,
    string? HeroImageUrl,
    IReadOnlyList<MilestoneResponse> Milestones,
    IReadOnlyList<BoardMemberResponse> BoardMembers
)
{
    public static async Task<AboutResponse> ReadAsync(AppDbContext db, CancellationToken ct)
    {
        var organization = await db.CurrentOrganization.AsNoTracking().SingleAsync(ct);
        var files = await db.Set<StoredFile>()
            .AsNoTracking()
            .Where(f =>
                f.OwnerKind == FileOwnerKind.OrganizationHeroImage
                || f.OwnerKind == FileOwnerKind.MilestoneImage
                || f.OwnerKind == FileOwnerKind.BoardMemberPicture
            )
            .Select(f => new { f.Id, f.OwnerId })
            .ToDictionaryAsync(f => f.OwnerId, f => f.Id, ct);
        var milestones = await db.Set<Milestone>()
            .AsNoTracking()
            .OrderBy(m => m.Year)
            .ThenBy(m => m.Title)
            .ThenBy(m => m.Id)
            .ToListAsync(ct);
        // The role is stored as text, so its order is the enum's, applied here.
        var board = (await db.Set<BoardMember>().AsNoTracking().ToListAsync(ct))
            .OrderBy(b => b.Role)
            .ThenBy(b => b.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(b => b.Id);

        return new AboutResponse(
            organization.HeroText,
            organization.MissionText,
            organization.ValuesText,
            OrganizationImages.Url(Find(organization.Id)),
            [.. milestones.Select(m => MilestoneResponse.From(m, Find(m.Id)))],
            [.. board.Select(b => BoardMemberResponse.From(b, Find(b.Id)))]
        );

        Guid? Find(Guid owner) => files.TryGetValue(owner, out var id) ? id : null;
    }
}
