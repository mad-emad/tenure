using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;

namespace Tenure.Api.Features.People.EmployeeImports;

/// <summary>
/// <c>POST /api/v1/employee-imports/preview</c>: parses and checks the workbook and returns, per
/// row, "will create", "will update" or its errors, with totals. It saves nothing (PPL-51).
/// </summary>
public static class PreviewEmployeeImport
{
    public sealed record Row(
        int Number,
        ImportRowAction Action,
        string? EmployeeNumber,
        string? Name,
        IReadOnlyList<ImportIssue> Errors,
        IReadOnlyList<ImportIssue> Warnings
    );

    public sealed record Response(
        IReadOnlyList<Row> Rows,
        int ToCreate,
        int ToUpdate,
        int WithErrors
    );

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/preview", Handle)
            .WithName(nameof(PreviewEmployeeImport))
            .AcceptsEmployeeImport()
            .DisableAntiforgery()
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<Response>> Handle(
        IFormFile? file,
        [FromForm, StringLength(ImportSource.SampleKeyMaxLength)] string? sampleKey,
        CurrentUser user,
        IFileStore store,
        ImportPlanner planner,
        PeopleGuards guards,
        CancellationToken ct
    )
    {
        var (sheet, _) = await ImportSource.ReadAsync(
            file,
            TextInput.Clean(sampleKey),
            user,
            store,
            ct
        );
        var plan = await planner.PlanAsync(sheet, ct);
        var rows = plan
            .Rows.Select(r => new Row(
                r.Number,
                r.Action,
                r.EmployeeNumber,
                r.Values.Name,
                [.. r.Errors],
                [.. r.Warnings]
            ))
            .ToList();
        await guards.EnsurePeopleLimitAsync(
            rows.Count(r => r.Action == ImportRowAction.Create),
            ct
        );
        return TypedResults.Ok(
            new Response(
                rows,
                rows.Count(r => r.Action == ImportRowAction.Create),
                rows.Count(r => r.Action == ImportRowAction.Update),
                rows.Count(r => r.Action == ImportRowAction.Error)
            )
        );
    }
}
