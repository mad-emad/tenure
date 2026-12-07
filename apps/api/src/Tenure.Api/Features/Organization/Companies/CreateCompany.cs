using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Organization.Companies;

/// <summary>
/// <c>POST /api/v1/companies</c>: an Admin adds a company whose name is not yet used, ignoring
/// letter case, under an optional parent of this organization (ORG-10, ORG-11, ORG-14).
/// </summary>
public static class CreateCompany
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("", Handle)
            .WithName(nameof(CreateCompany))
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Created<CompanyResponse>> Handle(
        CompanyRequest request,
        AppDbContext db,
        OrgClock clock,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var details = request.ToDetails();
        var company = Company.Create(details);
        await CompanyChecks.EnsureValidAsync(db, company.Id, details, clock.Today, ct);

        db.Add(company);
        activity.Record(ActivityAction.Created, company);
        await db.SaveChangesAsync(ct);

        return TypedResults.Created(
            $"/api/v1/companies/{company.Id}",
            (await CompanyResponse.ReadAsync(db, company.Id, clock.Today, ct))!
        );
    }
}
