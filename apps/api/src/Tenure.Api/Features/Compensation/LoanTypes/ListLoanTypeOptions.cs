using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Compensation.Domain;

namespace Tenure.Api.Features.Compensation.LoanTypes;

/// <summary>
/// <c>GET /api/v1/loan-types/options</c>: the active loan types, for anyone signed in to choose one
/// when asking for a loan (LOAN-01, LOAN-02), unpaged and sorted by name.
/// </summary>
public static class ListLoanTypeOptions
{
    public sealed record Item(Guid Id, string Name, string Description);

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/options", Handle)
            .WithName(nameof(ListLoanTypeOptions))
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<List<Item>>> Handle(AppDbContext db, CancellationToken ct) =>
        TypedResults.Ok(
            await db.Set<LoanType>()
                .AsNoTracking()
                .Where(t => t.IsActive)
                .OrderBy(t => t.Name)
                .ThenBy(t => t.Id)
                .Select(t => new Item(t.Id, t.Name, t.Description))
                .ToListAsync(ct)
        );
}
