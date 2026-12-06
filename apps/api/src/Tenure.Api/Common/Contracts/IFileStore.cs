namespace Tenure.Api.Common.Contracts;

/// <summary>
/// The file store of 08-self-hosting.md HOST-60. Keys are <c>org/&lt;organizationId&gt;/&lt;uuid&gt;</c>
/// and never contain a user-supplied name; <c>sample/</c> keys are read-only built-in samples.
/// </summary>
public interface IFileStore
{
    /// <summary>Stores the content under a new key of the entered organization and returns the key.</summary>
    public Task<string> SaveAsync(Stream content, CancellationToken ct);

    public Task<Stream> OpenReadAsync(string key, CancellationToken ct);

    public Task DeleteAsync(string key, CancellationToken ct);

    /// <summary>Removes every key of the organization (DM-111).</summary>
    public Task DeleteOrganizationAsync(Guid organizationId, CancellationToken ct);
}
