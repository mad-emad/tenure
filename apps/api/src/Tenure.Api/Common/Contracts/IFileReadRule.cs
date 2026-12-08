using Tenure.Api.Common.Files;

namespace Tenure.Api.Common.Contracts;

/// <summary>Checks whether the caller may read the record that owns a file.</summary>
public interface IFileReadRule
{
    public FileOwnerKind OwnerKind { get; }
    public Task<bool> CanReadAsync(Guid ownerId, CancellationToken ct);
}
