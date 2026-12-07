using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Features.People.EmployeeImports;

/// <summary>
/// <c>POST /api/v1/employee-imports</c>: checks the same workbook again against the data as it is
/// now; with any row error nothing is saved and the errors come back as 400
/// <c>common.validation_failed</c> keyed <c>row &lt;n&gt;: &lt;column&gt;</c>; otherwise every row
/// is applied in one transaction (PPL-51, PPL-57).
/// </summary>
public static class CommitEmployeeImport
{
    public sealed record Response(int Created, int Updated);

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("", Handle)
            .WithName(nameof(CommitEmployeeImport))
            .AcceptsEmployeeImport()
            .DisableAntiforgery()
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Results<Ok<Response>, ProblemHttpResult>> Handle(
        IFormFile? file,
        [FromForm, StringLength(ImportSource.SampleKeyMaxLength)] string? sampleKey,
        AppDbContext db,
        CurrentUser user,
        IFileStore store,
        ImportPlanner planner,
        ImportApplier applier,
        PeopleGuards guards,
        CancellationToken ct
    )
    {
        var (sheet, fileName) = await ImportSource.ReadAsync(
            file,
            TextInput.Clean(sampleKey),
            user,
            store,
            ct
        );
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        // The plan's checks (numbers, emails, reporting lines) read the organization as it is
        // while nobody else can change it (DM-151, DM-152).
        await guards.LockAsync(ct);
        var plan = await planner.PlanAsync(sheet, ct);
        if (plan.HasErrors)
        {
            return TypedResults.Problem(RowErrors(plan));
        }

        var (created, updated) = await applier.ApplyAsync(plan, fileName, ct);
        await transaction.CommitAsync(ct);
        return TypedResults.Ok(new Response(created, updated));
    }

    internal static ProblemDetails RowErrors(ImportPlan plan) =>
        ProblemWriter.Create(
            CommonErrors.ValidationFailed,
            extensions: new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["errors"] = plan
                    .Rows.SelectMany(r =>
                        r.Errors.Select(e => (Key: $"row {r.Number}: {e.Column}", e.Message))
                    )
                    .GroupBy(e => e.Key, StringComparer.Ordinal)
                    .ToDictionary(
                        g => g.Key,
                        g => g.Select(e => e.Message).ToArray(),
                        StringComparer.Ordinal
                    ),
            }
        );
}
