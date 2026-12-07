using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.People.RecordComments;

/// <summary>
/// <c>GET /api/v1/record-comments</c>: the record comments on one person or one company, newest
/// first, 20 per page unless asked otherwise (PPL-70, PPL-73). Admins only.
/// </summary>
public static class ListRecordComments
{
    public const int DefaultPageSize = 20;

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListRecordComments))
            .WithDescription("Give exactly one of `employeeId` and `companyId`.")
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<PagedResponse<RecordCommentResponse>>> Handle(
        [FromQuery] int? page,
        [FromQuery] int? pageSize,
        [FromQuery] Guid? employeeId,
        [FromQuery] Guid? companyId,
        AppDbContext db,
        CurrentUser user,
        CancellationToken ct
    )
    {
        await RecordOwner.EnsureAsync(db, employeeId, companyId, ct);
        var paging = new PagedRequest { Page = page, PageSize = pageSize ?? DefaultPageSize };
        if (paging.PageNumber < 1 || paging.Size is < 1 or > PagedRequest.MaxPageSize)
        {
            throw new InvalidRequestException("pageSize", "Choose a page size from 1 to 100.");
        }

        var comments = db.Set<Comment>().AsNoTracking();
        comments = employeeId is { } person
            ? comments.Where(c => c.EmployeeId == person)
            : comments.Where(c => c.CompanyId == companyId);
        var ordered = comments.OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id);
        var result = await RecordCommentQueries
            .Responses(db, ordered, user.EmployeeId)
            .ToPagedResponseAsync(paging, ct);
        return TypedResults.Ok(result);
    }
}

/// <summary>A record comment belongs to exactly one person or one company of the organization.</summary>
public static class RecordOwner
{
    public static async Task EnsureAsync(
        AppDbContext db,
        Guid? employeeId,
        Guid? companyId,
        CancellationToken ct
    )
    {
        if (employeeId.HasValue == companyId.HasValue)
        {
            throw new InvalidRequestException(
                "employeeId",
                "Give either a person or a company, not both."
            );
        }

        if (employeeId is { } person)
        {
            await db.RequireReferenceAsync<Employee>(person, "employeeId", ct);
        }
        else
        {
            await db.RequireReferenceAsync<Company>(companyId!.Value, "companyId", ct);
        }
    }
}
