using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Features.Compensation.Loans;
using Tenure.Api.Features.Compensation.LoanTypes;
using Tenure.Api.Features.Compensation.PayStructures;
using Tenure.Api.Features.Compensation.SalaryComponents;

namespace Tenure.Api.Features.Compensation;

/// <summary>
/// The Compensation module's services and route groups: the only place its routes are composed
/// (05-architecture.md API-05, the prefixes of API-56).
/// </summary>
public sealed class CompensationEndpoints : IEndpointGroup
{
    private const string Tag = "compensation";

    public void AddServices(IServiceCollection services)
    {
        services.AddScoped<WaitingSteps>();
        services.AddScoped<IWaitingSteps>(sp => sp.GetRequiredService<WaitingSteps>());
        services.AddScoped<IDailyTask, CompensationDailyTask>();
        services.AddScoped<IDemoSeed, CompensationDemoSeed>();
    }

    public void Map(IEndpointRouteBuilder app)
    {
        MapPay(app);
        MapLoans(app);
    }

    private static void MapPay(IEndpointRouteBuilder app)
    {
        var components = app.MapApiGroup("salary-components", Tag);
        ListSalaryComponents.Map(components);
        ListSalaryComponentOptions.Map(components);
        CreateSalaryComponent.Map(components);
        UpdateSalaryComponent.Map(components);
        DeleteSalaryComponent.Map(components);

        var structures = app.MapApiGroup("pay-structures", Tag);
        ListPayStructures.Map(structures);
        GetPayStructure.Map(structures);
        UpdatePayStructure.Map(structures);
        GetPayslipPreview.Map(structures);
        AddComponentAssignment.Map(structures);
        UpdateComponentAssignment.Map(structures);
        RemoveComponentAssignment.Map(structures);

        GetMyPay.Map(app.MapApiGroup("me/pay", Tag));
        GetMyPayslipPreview.Map(app.MapApiGroup("me/payslip-preview", Tag));
    }

    private static void MapLoans(IEndpointRouteBuilder app)
    {
        var types = app.MapApiGroup("loan-types", Tag);
        ListLoanTypes.Map(types);
        ListLoanTypeOptions.Map(types);
        CreateLoanType.Map(types);
        UpdateLoanType.Map(types);
        DeleteLoanType.Map(types);

        var mine = app.MapApiGroup("me/loans", Tag);
        ListMyLoans.Map(mine);
        RequestLoan.Map(mine);

        var loans = app.MapApiGroup("loans", Tag);
        ListLoans.Map(loans);
        ExportLoans.Map(loans);
        GetLoan.Map(loans);
        UpdateLoan.Map(loans);
        WithdrawLoan.Map(loans);
        ApproveLoan.Map(loans);
        RejectLoan.Map(loans);
        MarkLoanPaidOut.Map(loans);
        MarkLoanCompleted.Map(loans);
    }
}
