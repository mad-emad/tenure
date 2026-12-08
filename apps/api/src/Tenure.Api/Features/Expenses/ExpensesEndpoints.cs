using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Features.Expenses.ExpenseCategories;
using Tenure.Api.Features.Expenses.ExpenseRequests;
using Tenure.Api.Features.Expenses.ExpenseSummary;

namespace Tenure.Api.Features.Expenses;

/// <summary>
/// The Expenses module's services and route groups: the only place its routes are composed
/// (05-architecture.md API-05, API-56).
/// </summary>
public sealed class ExpensesEndpoints : IEndpointGroup
{
    private const string Tag = "expenses";

    public void AddServices(IServiceCollection services)
    {
        services.AddScoped<WaitingSteps>();
        services.AddScoped<IWaitingSteps>(sp => sp.GetRequiredService<WaitingSteps>());
        services.AddScoped<IDailyTask, ExpensesDailyTask>();
        services.AddScoped<IDemoSeed, ExpensesDemoSeed>();
        services.AddScoped<IFileReadRule, ExpenseReceiptFileReadRule>();
    }

    public void Map(IEndpointRouteBuilder app)
    {
        var categories = app.MapApiGroup("expense-categories", Tag);
        ListExpenseCategories.Map(categories);
        ListExpenseCategoryOptions.Map(categories);
        GetExpenseCategory.Map(categories);
        CreateExpenseCategory.Map(categories);
        UpdateExpenseCategory.Map(categories);
        DeleteExpenseCategory.Map(categories);

        var mine = app.MapApiGroup("me/expense-requests", Tag);
        ListMyExpenseRequests.Map(mine);
        FileExpenseRequest.Map(mine);

        var team = app.MapApiGroup("team/expense-requests", Tag);
        ListTeamExpenseRequests.Map(team);

        var requests = app.MapApiGroup("expense-requests", Tag);
        ListExpenseRequests.Map(requests);
        GetExpenseRequest.Map(requests);
        UpdateExpenseRequest.Map(requests);
        WithdrawExpenseRequest.Map(requests);
        ApproveExpenseRequest.Map(requests);
        RejectExpenseRequest.Map(requests);
        MarkExpenseRequestPaid.Map(requests);
        AddExpenseReceipt.Map(requests);
        DeleteExpenseReceipt.Map(requests);

        var summary = app.MapApiGroup("expense-summary", Tag);
        GetExpenseSummary.Map(summary);
    }
}
