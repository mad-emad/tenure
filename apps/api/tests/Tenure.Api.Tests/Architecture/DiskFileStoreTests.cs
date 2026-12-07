using Microsoft.Extensions.Options;
using Tenure.Api.Common.Configuration;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Tests.Architecture;

/// <summary>The disk file store under any spelling of its folder (08-self-hosting.md HOST-60, HOST-65).</summary>
[Trait("Kind", "Unit")]
public sealed class DiskFileStoreTests : IDisposable
{
    private readonly string _folder = Path.Combine(
        Path.GetTempPath(),
        $"tenure-store-{Guid.NewGuid():N}"
    );

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Theory]
    [Trait("Req", "HOST-60")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Saves_reads_and_deletes_with_or_without_a_trailing_separator(bool trailing)
    {
        Directory.CreateDirectory(_folder);
        var tenant = new TenantContext();
        using var entered = tenant.Enter(Guid.CreateVersion7());
        var store = new DiskFileStore(
            Options.Create(
                new StorageOptions
                {
                    Path = trailing ? _folder + Path.DirectorySeparatorChar : _folder,
                }
            ),
            tenant
        );

        var key = await store.SaveAsync(new MemoryStream([1, 2, 3]), Ct);
        byte[] read;
        await using (var stream = await store.OpenReadAsync(key, Ct))
        {
            using var copy = new MemoryStream();
            await stream.CopyToAsync(copy, Ct);
            read = copy.ToArray();
        }

        await store.DeleteAsync(key, Ct);

        Assert.Equal([1, 2, 3], read);
        Assert.Empty(Directory.EnumerateFiles(_folder, "*", SearchOption.AllDirectories));
    }

    [Fact]
    [Trait("Req", "HOST-60")]
    public async Task A_key_that_leaves_the_folder_is_refused()
    {
        var store = new DiskFileStore(
            Options.Create(new StorageOptions { Path = _folder + Path.DirectorySeparatorChar }),
            new TenantContext()
        );

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            store.OpenReadAsync("../outside", Ct)
        );
    }
}
