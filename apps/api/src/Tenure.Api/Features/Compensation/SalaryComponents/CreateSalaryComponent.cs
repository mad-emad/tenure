using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Compensation.Domain;

namespace Tenure.Api.Features.Compensation.SalaryComponents;

/// <summary>
/// <c>POST /api/v1/salary-components</c>: a holder of the compensation permission adds a
/// component whose name is not yet used, ignoring letter case (COMP-01, COMP-02, X-82).
/// </summary>
public static class CreateSalaryComponent
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("", Handle)
            .WithName(nameof(CreateSalaryComponent))
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Compensation);

    internal static async Task<Created<SalaryComponentResponse>> Handle(
        SalaryComponentRequest request,
        AppDbContext db,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var name = request.Name;
        if (await db.Set<SalaryComponent>().AnyAsync(c => c.Name == name, ct))
        {
            throw DomainException.Taken("name");
        }

        var component = new SalaryComponent(name, request.Description ?? "", request.Kind!.Value);
        if (request.IsActive == false)
        {
            component.Change(component.Name, component.Description, component.Kind, false);
        }

        db.Add(component);
        activity.Record(ActivityAction.Created, component);
        await db.SaveChangesAsync(ct);

        return TypedResults.Created(
            $"/api/v1/salary-components/{component.Id}",
            await SalaryComponentResponse.LoadAsync(db, component, ct)
        );
    }
}
