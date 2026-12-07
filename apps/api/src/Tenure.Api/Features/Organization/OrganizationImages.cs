using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Features.Organization;

/// <summary>
/// The one image each organization record may carry: the logo, the hero image, a milestone's
/// image, a board member's picture, a company's logo (03-data-model.md DM-110, ORG-06, ORG-10,
/// ORG-41 to ORG-43). Replacing or removing an image, or deleting its owner, removes the old file
/// row in the owner's unit of work; the bytes of an uploaded file are removed after the save, and
/// sample bytes never (DM-111, X-63, X-64).
/// </summary>
public sealed class OrganizationImages(AppDbContext db, FileUploads uploads, IFileStore store)
{
    private readonly List<string> _removedKeys = [];

    /// <summary>The download address of the owner's image, or null (API-64).</summary>
    public static string? Url(Guid? fileId) => fileId is { } id ? $"/api/v1/files/{id}" : null;

    /// <summary>Puts an upload or a built-in sample in place of the owner's current image.</summary>
    public async Task<StoredFile> ReplaceAsync(
        FileOwnerKind kind,
        Guid ownerId,
        IFormFile? file,
        string? sampleKey,
        CancellationToken ct
    )
    {
        await RemoveAsync(kind, ownerId, ct);
        return await uploads.AttachAsync(
            file,
            sampleKey,
            kind,
            ownerId,
            FilePurpose.Picture,
            "file",
            ct
        );
    }

    /// <summary>Removes the owner's image, if it has one, from the current unit of work.</summary>
    public async Task RemoveAsync(FileOwnerKind kind, Guid ownerId, CancellationToken ct)
    {
        var rows = await db.Set<StoredFile>()
            .Where(f => f.OwnerKind == kind && f.OwnerId == ownerId)
            .ToListAsync(ct);
        db.RemoveRange(rows);
        _removedKeys.AddRange(rows.Where(r => !r.IsSample).Select(r => r.StorageKey));
    }

    /// <summary>Saves the unit of work, then removes the bytes of the uploads it let go.</summary>
    public async Task SaveAsync(CancellationToken ct)
    {
        await db.SaveChangesAsync(ct);
        foreach (var key in _removedKeys)
        {
            await store.DeleteAsync(key, ct);
        }

        _removedKeys.Clear();
    }
}
