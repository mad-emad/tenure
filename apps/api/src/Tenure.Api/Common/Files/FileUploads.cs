using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Common.Files;

/// <summary>
/// The upload helper (04-security.md SEC-50 to SEC-54): checks the demo rule, the size and the
/// detected type, stores the bytes under a server key and adds the stored-file row to the
/// current unit of work, so the row is saved with its owner (DM-111). It is also the one helper
/// that deletes an owner's files: <see cref="DeleteForOwnerAsync"/> removes the rows in the
/// owner's unit of work and <see cref="SaveAsync"/> removes the uploaded bytes after the save.
/// The caller has already applied the owning record's edit rule. When the request ends, the
/// bytes of an upload whose row was never saved (a refused rule, a conflict, a rolled-back
/// transaction) are removed, so no file exists without an owner (05-architecture.md §3.4).
/// </summary>
public sealed partial class FileUploads(
    AppDbContext db,
    IFileStore store,
    CurrentUser user,
    ILogger<FileUploads> logger
) : IAsyncDisposable
{
    private const int HeadLength = 16;

    private readonly List<string> _releasedKeys = [];
    private readonly List<string> _storedKeys = [];

    /// <summary>
    /// Attaches either an uploaded file or a built-in sample. In a demo organization a file body
    /// answers 403 <c>demo.uploads_disabled</c> and a sample key is accepted (SEC-53).
    /// </summary>
    public async Task<StoredFile> AttachAsync(
        IFormFile? file,
        string? sampleKey,
        FileOwnerKind ownerKind,
        Guid ownerId,
        FilePurpose purpose,
        string field,
        CancellationToken ct
    )
    {
        if (file is not null && user.IsSignedIn && user.IsDemoOrganization)
        {
            throw DemoRestrictions.UploadsDisabled();
        }

        StoredFile row;
        if (file is not null)
        {
            row = await StoreAsync(file, ownerKind, ownerId, purpose, ct);
        }
        else if (!string.IsNullOrEmpty(sampleKey))
        {
            var sample = SampleFiles.Find(sampleKey)
                ?? throw DomainException.InvalidReference(field);
            EnsureAllowed(sample.ContentType, purpose);
            row = StoredFile.Sample(ownerKind, ownerId, sample);
        }
        else
        {
            throw new InvalidRequestException(field, "A file is required.");
        }

        db.Add(row);
        return row;
    }

    /// <summary>
    /// Removes every stored file of the owner from the current unit of work (DM-111): when the
    /// owner is deleted, or before its one file is replaced. The bytes stay until
    /// <see cref="SaveAsync"/> has saved, so a failed save loses nothing.
    /// </summary>
    public Task DeleteForOwnerAsync(FileOwnerKind ownerKind, Guid ownerId, CancellationToken ct) =>
        DeleteForOwnersAsync(ownerKind, [ownerId], ct);

    /// <summary>
    /// As <see cref="DeleteForOwnerAsync"/>, for several owners of one kind: the children deleted
    /// with their parent by cascade (DM-111).
    /// </summary>
    public async Task DeleteForOwnersAsync(
        FileOwnerKind ownerKind,
        IReadOnlyCollection<Guid> ownerIds,
        CancellationToken ct
    )
    {
        if (ownerIds.Count == 0)
        {
            return;
        }

        var rows = await db.Set<StoredFile>()
            .Where(f => f.OwnerKind == ownerKind && ownerIds.Contains(f.OwnerId))
            .ToListAsync(ct);
        db.RemoveRange(rows);
        // Sample bytes are shared by every demo organization and never deleted (X-64).
        _releasedKeys.AddRange(rows.Where(r => !r.IsSample).Select(r => r.StorageKey));
    }

    /// <summary>Removes one authorized file and schedules its uploaded bytes for release after commit.</summary>
    public void Delete(StoredFile file)
    {
        db.Remove(file);
        if (!file.IsSample)
        {
            _releasedKeys.Add(file.StorageKey);
        }
    }

    /// <summary>
    /// Saves the unit of work, then removes the bytes of the uploads deleted in it (DM-111). A
    /// handler that commits its own transaction calls <see cref="RemoveReleasedBytesAsync"/>
    /// after the commit instead.
    /// </summary>
    public async Task SaveAsync(CancellationToken ct)
    {
        await db.SaveChangesAsync(ct);
        await RemoveReleasedBytesAsync(ct);
    }

    /// <summary>Removes the bytes of the uploads deleted since the last call; call it after the commit.</summary>
    public async Task RemoveReleasedBytesAsync(CancellationToken ct)
    {
        foreach (var key in _releasedKeys)
        {
            await store.DeleteAsync(key, ct);
        }

        _releasedKeys.Clear();
    }

    private async Task<StoredFile> StoreAsync(
        IFormFile file,
        FileOwnerKind ownerKind,
        Guid ownerId,
        FilePurpose purpose,
        CancellationToken ct
    )
    {
        if (file.Length > FileContent.MaxBytes)
        {
            throw new DomainException(CommonErrors.PayloadTooLarge);
        }

        await using var content = file.OpenReadStream();
        var head = new byte[HeadLength];
        var read = await content.ReadAtLeastAsync(head, HeadLength, throwOnEndOfStream: false, ct);
        var contentType = FileContent.Detect(head.AsSpan(0, read))
            ?? throw new DomainException(CommonErrors.FileTypeNotAllowed);
        EnsureAllowed(contentType, purpose);

        content.Position = 0;
        var key = await store.SaveAsync(content, ct);
        _storedKeys.Add(key);
        return StoredFile.Upload(ownerKind, ownerId, file.FileName, contentType, file.Length, key);
    }

    /// <summary>Removes the bytes stored in this request whose row was not saved.</summary>
    public async ValueTask DisposeAsync()
    {
        if (_storedKeys.Count == 0)
        {
            return;
        }

        try
        {
            var saved = await db.Set<StoredFile>()
                .AsNoTracking()
                .Where(f => _storedKeys.Contains(f.StorageKey))
                .Select(f => f.StorageKey)
                .ToListAsync(CancellationToken.None);
            foreach (var key in _storedKeys.Except(saved, StringComparer.Ordinal))
            {
                await store.DeleteAsync(key, CancellationToken.None);
            }
        }
        // The request's own answer stands; bytes left behind cost only disk space.
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogCleanupFailed(logger, exception);
        }

        _storedKeys.Clear();
    }

    private static void EnsureAllowed(string contentType, FilePurpose purpose)
    {
        var allowed =
            purpose == FilePurpose.Picture
                ? FileContent.IsPicture(contentType)
                : FileContent.IsDocument(contentType);
        if (!allowed)
        {
            throw new DomainException(CommonErrors.FileTypeNotAllowed);
        }
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "The bytes of an upload whose record was not saved could not be removed"
    )]
    private static partial void LogCleanupFailed(ILogger logger, Exception exception);
}
