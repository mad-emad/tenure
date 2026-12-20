using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// Deleting an owner deletes its file rows in the owner's unit of work, through the one helper,
/// and the bytes of its uploads after the save; sample bytes are never deleted (03-data-model.md
/// DM-111, cross-cutting X-63, X-64). Each test deletes as a module does when it removes a
/// record with an image or attachment.
/// </summary>
[Trait("Kind", "Integration")]
public sealed class FileOwnerDeletionTests(TestHost host)
{
    // The PNG signature and the start of an IHDR chunk: enough for the leading-byte check.
    private static readonly byte[] Png =
    [
        0x89,
        0x50,
        0x4E,
        0x47,
        0x0D,
        0x0A,
        0x1A,
        0x0A,
        0x00,
        0x00,
        0x00,
        0x0D,
        0x49,
        0x48,
        0x44,
        0x52,
    ];

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "DM-111")]
    public async Task Deleting_an_owner_removes_its_rows_and_after_the_save_its_upload_bytes()
    {
        var api = await host.ApiAsync();
        var organization = await TestOrganization.CreateAsync(api, Ct);
        var owner = Guid.CreateVersion7();
        var neighbour = Guid.CreateVersion7();
        // An expense item may hold several attachments, uploads and samples alike.
        const FileOwnerKind kind = FileOwnerKind.ExpenseItemAttachment;
        var upload = await UploadAsync(organization, kind, owner);
        var secondUpload = await UploadAsync(organization, kind, owner);
        var sample = await AddSampleAsync(organization, kind, owner);
        var otherOwner = await UploadAsync(organization, kind, neighbour);
        var otherKind = await UploadAsync(organization, FileOwnerKind.AssetImage, owner);

        await organization.WriteAsync(
            async (services, _) =>
            {
                var uploads = services.GetRequiredService<FileUploads>();
                await uploads.DeleteForOwnerAsync(kind, owner, Ct);

                // Until the save, nothing is lost if it fails.
                Assert.True(api.Files.Content.ContainsKey(upload.StorageKey));

                await uploads.SaveAsync(Ct);
            },
            Ct
        );

        var left = await IdsAsync(organization);
        Assert.DoesNotContain(upload.Id, left);
        Assert.DoesNotContain(secondUpload.Id, left);
        Assert.DoesNotContain(sample.Id, left);
        Assert.Contains(otherOwner.Id, left);
        Assert.Contains(otherKind.Id, left);
        Assert.False(api.Files.Content.ContainsKey(upload.StorageKey));
        Assert.False(api.Files.Content.ContainsKey(secondUpload.StorageKey));
        Assert.True(api.Files.Content.ContainsKey(sample.StorageKey));
        Assert.True(api.Files.Content.ContainsKey(otherOwner.StorageKey));
        Assert.True(api.Files.Content.ContainsKey(otherKind.StorageKey));
    }

    [Fact]
    [Trait("Req", "DM-111")]
    public async Task Children_deleted_by_cascade_lose_their_files_in_one_call()
    {
        var api = await host.ApiAsync();
        var organization = await TestOrganization.CreateAsync(api, Ct);
        var first = await UploadAsync(
            organization,
            FileOwnerKind.AnnouncementCommentAttachment,
            Guid.CreateVersion7()
        );
        var second = await UploadAsync(
            organization,
            FileOwnerKind.AnnouncementCommentAttachment,
            Guid.CreateVersion7()
        );

        await organization.WriteAsync(
            async (services, _) =>
            {
                var uploads = services.GetRequiredService<FileUploads>();
                await uploads.DeleteForOwnersAsync(
                    FileOwnerKind.AnnouncementCommentAttachment,
                    [first.OwnerId, second.OwnerId],
                    Ct
                );
                await uploads.SaveAsync(Ct);
            },
            Ct
        );

        var left = await IdsAsync(organization);
        Assert.DoesNotContain(first.Id, left);
        Assert.DoesNotContain(second.Id, left);
        Assert.False(api.Files.Content.ContainsKey(first.StorageKey));
        Assert.False(api.Files.Content.ContainsKey(second.StorageKey));
    }

    [Fact]
    [Trait("Req", "DM-111")]
    public async Task An_owner_without_files_deletes_nothing()
    {
        var organization = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var kept = await UploadAsync(
            organization,
            FileOwnerKind.CompanyLogo,
            Guid.CreateVersion7()
        );

        await organization.WriteAsync(
            async (services, _) =>
            {
                var uploads = services.GetRequiredService<FileUploads>();
                await uploads.DeleteForOwnerAsync(
                    FileOwnerKind.CompanyLogo,
                    Guid.CreateVersion7(),
                    Ct
                );
                await uploads.DeleteForOwnersAsync(FileOwnerKind.CompanyLogo, [], Ct);
                await uploads.SaveAsync(Ct);
            },
            Ct
        );

        Assert.Contains(kept.Id, await IdsAsync(organization));
    }

    [Fact]
    [Trait("Req", "DM-111")]
    public async Task An_upload_whose_record_is_not_saved_leaves_no_bytes()
    {
        var api = await host.ApiAsync();
        var organization = await TestOrganization.CreateAsync(api, Ct);
        var saved = await UploadAsync(
            organization,
            FileOwnerKind.AssetImage,
            Guid.CreateVersion7()
        );
        string key;

        await using (var scope = api.Services.CreateAsyncScope())
        {
            scope.ServiceProvider.GetRequiredService<TenantContext>().Enter(organization.Id);
            using var content = new MemoryStream(Png);
            var file = new FormFile(content, 0, Png.Length, "file", "logo.png");
            var unsaved = await scope
                .ServiceProvider.GetRequiredService<FileUploads>()
                .AttachAsync(
                    file,
                    null,
                    FileOwnerKind.AssetImage,
                    Guid.CreateVersion7(),
                    FilePurpose.Picture,
                    "file",
                    Ct
                );
            key = unsaved.StorageKey;
            Assert.True(api.Files.Content.ContainsKey(key));
            // The request ends without saving, as when a rule refuses it after the upload.
        }

        Assert.False(api.Files.Content.ContainsKey(key));
        Assert.True(api.Files.Content.ContainsKey(saved.StorageKey));
    }

    private static async Task<StoredFile> UploadAsync(
        TestOrganization organization,
        FileOwnerKind kind,
        Guid ownerId
    )
    {
        StoredFile stored = null!;
        await organization.WriteAsync(
            async (services, _) =>
            {
                using var content = new MemoryStream(Png);
                var file = new FormFile(content, 0, Png.Length, "file", "logo.png");
                stored = await services
                    .GetRequiredService<FileUploads>()
                    .AttachAsync(file, null, kind, ownerId, FilePurpose.Picture, "file", Ct);
            },
            Ct
        );
        return stored;
    }

    // A sample row as a demo organization holds it, with bytes under its key, so a deletion
    // that wrongly removed sample bytes would show.
    private static async Task<StoredFile> AddSampleAsync(
        TestOrganization organization,
        FileOwnerKind kind,
        Guid ownerId
    )
    {
        var key = $"samples/probe-{Guid.CreateVersion7()}.png";
        organization.Api.Files.Content[key] = Png;
        var row = StoredFile.Sample(
            kind,
            ownerId,
            new SampleFile(key, "probe.png", "image/png", Png.Length)
        );
        await organization.WriteAsync(
            (_, db) =>
            {
                db.Add(row);
                return Task.CompletedTask;
            },
            Ct
        );
        return row;
    }

    private static Task<List<Guid>> IdsAsync(TestOrganization organization) =>
        organization.ReadAsync(db => db.Set<StoredFile>().Select(f => f.Id).ToListAsync(Ct));
}
