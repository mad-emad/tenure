using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Documents.Domain;

namespace Tenure.Api.Features.Documents.DocumentFolders;

public static class ListDocumentFolderOptions
{
    public sealed record Item(Guid Id, DocumentFolderKind Kind, string Name);

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/options", Handle)
            .WithName(nameof(ListDocumentFolderOptions))
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<List<Item>>> Handle(
        DocumentFolderKind? kind,
        AppDbContext db,
        CancellationToken ct
    )
    {
        var query = db.Set<DocumentFolder>().AsNoTracking();
        if (kind is { } k)
        {
            query = query.Where(f => f.Kind == k);
        }

        var items = await query
            .OrderBy(f => f.Name)
            .ThenBy(f => f.Id)
            .Select(f => new Item(f.Id, f.Kind, f.Name))
            .ToListAsync(ct);

        return TypedResults.Ok(items);
    }
}
