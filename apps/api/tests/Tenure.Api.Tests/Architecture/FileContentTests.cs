using Tenure.Api.Common.Files;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// The type of a file comes from its first bytes (04-security.md SEC-54): an Excel workbook is
/// detected for the employee import (PPL-50, DEMO-45), and is never a document or a picture
/// (02-rules/cross-cutting.md X-61).
/// </summary>
[Trait("Kind", "Unit")]
public sealed class FileContentTests
{
    [Theory]
    [Trait("Req", "SEC-54")]
    [InlineData(new byte[] { 0x50, 0x4B, 0x03, 0x04, 0x14, 0x00 }, FileContent.Xlsx)]
    [InlineData(new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2D, 0x31 }, FileContent.Pdf)]
    [InlineData(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }, FileContent.Jpeg)]
    [InlineData(new byte[] { 0x50, 0x4B, 0x05, 0x06 }, null)] // an empty zip has no entry
    [InlineData(new byte[] { 0x47, 0x49, 0x46, 0x38 }, null)] // GIF
    public void The_type_is_detected_from_the_leading_bytes(byte[] head, string? expected)
    {
        Assert.Equal(expected, FileContent.Detect(head));
    }

    [Theory]
    [Trait("Req", "X-61")]
    [InlineData(FileContent.Pdf, true, false)]
    [InlineData(FileContent.Png, true, true)]
    [InlineData(FileContent.Xlsx, false, false)]
    public void A_workbook_is_neither_a_document_nor_a_picture(
        string contentType,
        bool document,
        bool picture
    )
    {
        Assert.Equal(
            (document, picture),
            (FileContent.IsDocument(contentType), FileContent.IsPicture(contentType))
        );
    }
}
