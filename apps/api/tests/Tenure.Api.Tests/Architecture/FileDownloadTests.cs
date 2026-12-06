using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Tenure.Api.Common.Files;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Architecture;

/// <summary>Stored files are read only through <c>GET /api/v1/files/{id}</c> (04-security.md SEC-51, SEC-52, HOST-62).</summary>
[Trait("Kind", "Integration")]
public sealed class FileDownloadTests(TestHost host)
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
        0x01,
        0x02,
    ];

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "SEC-52")]
    public async Task Stored_picture_downloads_inline_and_is_not_found_from_another_organization()
    {
        var api = await host.ApiAsync();
        var organization = await TestOrganization.CreateAsync(api, Ct);
        var other = await TestOrganization.CreateAsync(api, Ct);
        var fileId = await StorePictureAsync(organization);
        using var owner = await AuthedClient.ForAsync(organization.Admin, Ct);
        using var stranger = await AuthedClient.ForAsync(other.Admin, Ct);

        using var downloaded = await owner.GetAsync($"/api/v1/files/{fileId}", Ct);
        using var refused = await stranger.GetAsync($"/api/v1/files/{fileId}", Ct);

        Assert.Equal(HttpStatusCode.OK, downloaded.StatusCode);
        Assert.Equal(Png, await downloaded.Content.ReadAsByteArrayAsync(Ct));
        Assert.Equal("image/png", downloaded.Content.Headers.ContentType?.MediaType);
        Assert.Equal("inline", downloaded.Content.Headers.ContentDisposition?.DispositionType);
        Assert.Equal(
            "nosniff",
            Assert.Single(downloaded.Headers.GetValues("X-Content-Type-Options"))
        );
        await Problems.AssertAsync(refused, HttpStatusCode.NotFound, "common.not_found");
    }

    [Fact]
    [Trait("Req", "SEC-52")]
    public async Task Anonymous_download_is_unauthenticated()
    {
        var organization = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var fileId = await StorePictureAsync(organization);
        using var client = AuthedClient.Anonymous(organization.Api);

        using var response = await client.GetAsync($"/api/v1/files/{fileId}", Ct);

        await Problems.AssertAsync(response, HttpStatusCode.Unauthorized, "common.unauthenticated");
    }

    private static async Task<Guid> StorePictureAsync(TestOrganization organization)
    {
        var id = Guid.Empty;
        await organization.WriteAsync(
            async (services, _) =>
            {
                using var content = new MemoryStream(Png);
                var file = new FormFile(content, 0, Png.Length, "picture", "ada.png");
                var stored = await services
                    .GetRequiredService<FileUploads>()
                    .AttachAsync(
                        file,
                        sampleKey: null,
                        FileOwnerKind.EmployeePicture,
                        organization.Admin.Id,
                        FilePurpose.Picture,
                        "picture",
                        Ct
                    );
                id = stored.Id;
            },
            Ct
        );
        return id;
    }
}
