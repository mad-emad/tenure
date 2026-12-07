using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Net.Http.Headers;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Common.Files;

/// <summary>
/// <c>GET /api/v1/files/{id}</c> (04-security.md SEC-52, 08-self-hosting.md HOST-62): the row is
/// loaded through the filtered context (404 for another organization), then the read rule of the
/// record it belongs to applies.
/// </summary>
public static class DownloadFile
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/{id:guid}", Handle)
            .WithName(nameof(DownloadFile))
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status200OK, contentType: "application/octet-stream")
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Results<FileStreamHttpResult, NotFound>> Handle(
        Guid id,
        AppDbContext db,
        FileReadRules rules,
        IFileStore store,
        HttpContext http,
        CancellationToken ct
    )
    {
        var file = await db.Set<StoredFile>()
            .AsNoTracking()
            .SingleOrDefaultAsync(f => f.Id == id, ct);
        if (file is null)
        {
            return TypedResults.NotFound();
        }

        if (!await rules.CanReadAsync(file, ct))
        {
            throw new DomainException(CommonErrors.Forbidden);
        }

        var headers = http.Response.Headers;
        headers.XContentTypeOptions = "nosniff";
        headers.ContentSecurityPolicy = "default-src 'none'; sandbox";
        headers.CacheControl = "private, no-store";
        var disposition = new ContentDispositionHeaderValue(
            file.IsPicture ? "inline" : "attachment"
        );
        disposition.SetHttpFileName(file.FileName);
        headers.ContentDisposition = disposition.ToString();

        var content = await store.OpenReadAsync(file.StorageKey, ct);
        return TypedResults.Stream(content, file.ContentType);
    }
}
