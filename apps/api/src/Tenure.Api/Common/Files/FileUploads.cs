using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Demo;

namespace Tenure.Api.Common.Files;

/// <summary>
/// The upload helper (04-security.md SEC-50 to SEC-54): checks the demo rule, the size and the
/// detected type, stores the bytes under a server key and adds the stored-file row to the
/// current unit of work, so the row is saved with its owner (DM-111). The caller has already
/// applied the owning record's edit rule.
/// </summary>
public sealed class FileUploads(AppDbContext db, IFileStore store, CurrentUser user)
{
    private const int HeadLength = 16;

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
            throw new DomainException(DemoErrors.UploadsDisabled);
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
        return StoredFile.Upload(ownerKind, ownerId, file.FileName, contentType, file.Length, key);
    }

    private static void EnsureAllowed(string contentType, FilePurpose purpose)
    {
        if (purpose == FilePurpose.Picture && !FileContent.IsPicture(contentType))
        {
            throw new DomainException(CommonErrors.FileTypeNotAllowed);
        }
    }
}
