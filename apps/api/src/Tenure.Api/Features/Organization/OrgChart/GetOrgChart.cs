using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Organization.OrgChart;

/// <summary>
/// <c>GET /api/v1/org-chart</c>: every person whose employment has not ended, with the directory
/// card fields, their place in the tree and their number of direct reports (ORG-33, ORG-36 to
/// ORG-38, 04-security.md AUTHZ-28). The people come from one query and the tree is assembled in
/// memory; the web app only draws it.
/// </summary>
public static class GetOrgChart
{
    /// <summary>
    /// One person. <c>ManagerId</c> is null for a root: no manager, a manager whose employment has
    /// ended, or a manager the filter leaves out (ORG-36, ORG-37). <c>DirectReports</c> counts
    /// every direct report, whatever the filter (ORG-33).
    /// </summary>
    public sealed record Node(
        Guid Id,
        string Name,
        string JobTitle,
        string? Department,
        string? PictureUrl,
        Guid? ManagerId,
        int DirectReports
    );

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(GetOrgChart))
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<List<Node>>> Handle(
        Guid? companyId,
        Guid? departmentId,
        AppDbContext db,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var today = clock.Today;
        var people = await db.Set<Employee>()
            .AsNoTracking()
            .Where(e => e.EndDate == null || e.EndDate >= today)
            .OrderBy(e => e.Name)
            .ThenBy(e => e.Id)
            .Select(e => new
            {
                e.Id,
                e.Name,
                e.JobTitle,
                e.CompanyId,
                e.DepartmentId,
                Department = db.Set<Department>()
                    .Where(d => d.Id == e.DepartmentId)
                    .Select(d => d.Name)
                    .FirstOrDefault(),
                e.ReportingManagerId,
            })
            .ToListAsync(ct);
        var pictures = await db.Set<StoredFile>()
            .AsNoTracking()
            .Where(f => f.OwnerKind == FileOwnerKind.EmployeePicture)
            .ToDictionaryAsync(f => f.OwnerId, f => f.Id, ct);

        var reports = people
            .Where(p => p.ReportingManagerId is not null)
            .GroupBy(p => p.ReportingManagerId!.Value)
            .ToDictionary(g => g.Key, g => g.Count());
        var shown = people
            .Where(p =>
                (companyId is null || p.CompanyId == companyId)
                && (departmentId is null || p.DepartmentId == departmentId)
            )
            .ToList();
        var shownIds = shown.Select(p => p.Id).ToHashSet();

        return TypedResults.Ok(
            shown
                .Select(p => new Node(
                    p.Id,
                    p.Name,
                    p.JobTitle,
                    p.Department,
                    OrganizationImages.Url(pictures.TryGetValue(p.Id, out var f) ? f : null),
                    p.ReportingManagerId is { } m && shownIds.Contains(m) ? m : null,
                    reports.GetValueOrDefault(p.Id)
                ))
                .ToList()
        );
    }
}
