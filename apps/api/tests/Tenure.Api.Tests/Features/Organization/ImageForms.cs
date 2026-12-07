using System.Net.Http.Headers;

namespace Tenure.Api.Tests.Features.Organization;

/// <summary>The multipart forms the module's image endpoints read (X-61).</summary>
public static class ImageForms
{
    // The PNG signature and the start of an IHDR chunk: enough for the leading-byte check.
    public static readonly byte[] Png =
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

    // A PDF header: a document, which an image field refuses.
    public static readonly byte[] Pdf = "%PDF-1.7 1 0 obj"u8.ToArray();

    public static MultipartFormDataContent File(byte[] bytes, string name, string type)
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(type);
        return new MultipartFormDataContent { { file, "file", name } };
    }

    public static MultipartFormDataContent Picture(string name = "logo.png") =>
        File(Png, name, "image/png");
}
