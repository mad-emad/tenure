using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Features.People;

/// <summary>
/// A person's picture rows. Removing one takes the row now and the stored bytes after the commit,
/// so a rolled-back change never loses a file that is still referenced. Sample files have no
/// bytes of their own (X-64).
/// </summary>
public static class PictureFiles
{
    public static async Task<IReadOnlyList<string>> RemoveAsync(
        AppDbContext db,
        Guid employeeId,
        CancellationToken ct
    )
    {
        var rows = await db.Set<StoredFile>()
            .Where(f => f.OwnerKind == FileOwnerKind.EmployeePicture && f.OwnerId == employeeId)
            .ToListAsync(ct);
        db.RemoveRange(rows);
        return [.. rows.Where(f => !f.IsSample).Select(f => f.StorageKey)];
    }

    public static async Task DeleteBytesAsync(
        IFileStore store,
        IReadOnlyList<string> keys,
        CancellationToken ct
    )
    {
        foreach (var key in keys)
        {
            await store.DeleteAsync(key, ct);
        }
    }
}
