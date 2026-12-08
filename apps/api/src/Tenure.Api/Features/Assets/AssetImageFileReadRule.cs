using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Assets.Domain;

namespace Tenure.Api.Features.Assets;

/// <summary>
/// Download authorization for asset photos (04-security.md SEC-52, 02-rules/assets.md AST-40):
/// Admins read every asset photo; the current holder reads photos of assets they hold now.
/// </summary>
internal sealed class AssetImageFileReadRule(Access access, AppDbContext db) : IFileReadRule
{
    public FileOwnerKind OwnerKind => FileOwnerKind.AssetImage;

    public async Task<bool> CanReadAsync(Guid assetId, CancellationToken ct)
    {
        var asset = await db.Set<Asset>()
            .AsNoTracking()
            .Where(a => a.Id == assetId)
            .Select(a => new { a.Status, a.HolderId })
            .SingleOrDefaultAsync(ct);

        return asset is not null
            && (
                access.IsAdmin
                || (
                    asset.Status == AssetStatus.Assigned
                    && asset.HolderId is { } holderId
                    && access.IsSelf(holderId)
                )
            );
    }
}
