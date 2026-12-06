using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Common.Files;

/// <summary>The metadata of one stored file (03-data-model.md DM-110); the bytes live behind <see cref="Contracts.IFileStore"/>.</summary>
public sealed class StoredFile : ITenantOwned, ICreationStamped
{
    public const int FileNameMaxLength = 255;
    public const int ContentTypeMaxLength = 100;
    public const int StorageKeyMaxLength = 300;

    private StoredFile() { } // for EF Core

    private StoredFile(
        FileOwnerKind ownerKind,
        Guid ownerId,
        string fileName,
        string contentType,
        long sizeBytes,
        string storageKey,
        bool isSample
    )
    {
        Id = Guid.CreateVersion7();
        OwnerKind = ownerKind;
        OwnerId = ownerId;
        FileName = FileNames.Clean(fileName);
        ContentType = contentType;
        SizeBytes = sizeBytes;
        StorageKey = storageKey;
        IsSample = isSample;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public FileOwnerKind OwnerKind { get; private set; }
    public Guid OwnerId { get; private set; }
    public string FileName { get; private set; } = "";
    public string ContentType { get; private set; } = "";
    public long SizeBytes { get; private set; }
    public string StorageKey { get; private set; } = "";
    public bool IsSample { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }

    public static StoredFile Upload(
        FileOwnerKind ownerKind,
        Guid ownerId,
        string fileName,
        string contentType,
        long sizeBytes,
        string storageKey
    ) => new(ownerKind, ownerId, fileName, contentType, sizeBytes, storageKey, isSample: false);

    public static StoredFile Sample(FileOwnerKind ownerKind, Guid ownerId, SampleFile sample) =>
        new(
            ownerKind,
            ownerId,
            sample.Name,
            sample.ContentType,
            sample.SizeBytes,
            sample.Key,
            isSample: true
        );

    /// <summary>Pictures are shown inline; everything else is a download (SEC-52).</summary>
    public bool IsPicture => FileContent.IsPicture(ContentType);
}
