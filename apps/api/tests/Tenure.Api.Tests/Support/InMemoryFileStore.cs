using System.Collections.Concurrent;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Tests.Support;

/// <summary>The in-memory file store of 07-testing.md TEST-02; keys are made as the real store makes them.</summary>
public sealed class InMemoryFiles
{
    public ConcurrentDictionary<string, byte[]> Content { get; } = new(StringComparer.Ordinal);
}

public sealed class InMemoryFileStore(InMemoryFiles files, TenantContext tenant) : IFileStore
{
    public async Task<string> SaveAsync(Stream content, CancellationToken ct)
    {
        var organizationId = tenant.OrganizationId
            ?? throw new InvalidOperationException(
                "A file is saved inside an entered organization."
            );
        var key = $"org/{organizationId}/{Guid.CreateVersion7()}";
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct);
        files.Content[key] = buffer.ToArray();
        return key;
    }

    public Task<Stream> OpenReadAsync(string key, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (files.Content.TryGetValue(key, out var bytes))
        {
            return Task.FromResult<Stream>(new MemoryStream(bytes, writable: false));
        }

        // Samples ship with the application and never go through SaveAsync.
        var sample = SampleFiles.Find(key)
            ?? throw new FileNotFoundException("No stored file has this key.", key);
        return Task.FromResult<Stream>(
            File.OpenRead(Path.Combine(DiskFileStore.SampleFolder, sample.Name))
        );
    }

    public Task DeleteAsync(string key, CancellationToken ct)
    {
        files.Content.TryRemove(key, out _);
        return Task.CompletedTask;
    }

    public Task DeleteOrganizationAsync(Guid organizationId, CancellationToken ct)
    {
        var prefix = $"org/{organizationId}/";
        foreach (
            var key in files.Content.Keys.Where(k => k.StartsWith(prefix, StringComparison.Ordinal))
        )
        {
            files.Content.TryRemove(key, out _);
        }

        return Task.CompletedTask;
    }
}
