using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Files;

namespace Tenure.Api.Features.People.EmployeeImports;

/// <summary>
/// The workbook of an import request: an uploaded file, or in a demo organization the built-in
/// <c>new-hires.xlsx</c> sample (PPL-50, DEMO-43, DEMO-45). A demo organization accepts no file
/// body.
/// </summary>
public static class ImportSource
{
    public const string SampleKey = DiskFileStore.SamplePrefix + "new-hires.xlsx";
    public const int SampleKeyMaxLength = 100;
    public const long MaxBytes = 2 * 1024 * 1024;

    public static async Task<(IReadOnlyList<ImportSheetRow> Rows, string FileName)> ReadAsync(
        IFormFile? file,
        string? sampleKey,
        CurrentUser user,
        IFileStore store,
        CancellationToken ct
    )
    {
        if (file is not null)
        {
            if (user.IsDemoOrganization)
            {
                throw DemoRestrictions.UploadsDisabled();
            }

            if (file.Length > MaxBytes)
            {
                throw new DomainException(CommonErrors.PayloadTooLarge);
            }

            await using var upload = file.OpenReadStream();
            await EnsureWorkbookAsync(upload, ct);
            return (ImportSheet.Read(upload), FileNames.Clean(file.FileName));
        }

        if (!string.Equals(sampleKey, SampleKey, StringComparison.Ordinal))
        {
            throw sampleKey is null
                ? new InvalidRequestException("file", "Choose a file to import.")
                : DomainException.InvalidReference("sampleKey");
        }

        await using var sample = await OpenSampleAsync(store, ct);
        return (ImportSheet.Read(sample), "new-hires.xlsx");
    }

    // The type comes from the content, never the name (SEC-54).
    private static async Task EnsureWorkbookAsync(Stream upload, CancellationToken ct)
    {
        var head = new byte[8];
        var read = await upload.ReadAtLeastAsync(head, head.Length, throwOnEndOfStream: false, ct);
        if (FileContent.Detect(head.AsSpan(0, read)) is not FileContent.Xlsx)
        {
            throw new InvalidRequestException("file", "Choose an Excel workbook (.xlsx).");
        }

        upload.Position = 0;
    }

    private static async Task<Stream> OpenSampleAsync(IFileStore store, CancellationToken ct)
    {
        try
        {
            return await store.OpenReadAsync(SampleKey, ct);
        }
        catch (FileNotFoundException)
        {
            throw DomainException.InvalidReference("sampleKey");
        }
    }
}
