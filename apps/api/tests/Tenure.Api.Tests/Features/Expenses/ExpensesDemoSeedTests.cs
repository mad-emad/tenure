using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Features.Expenses.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Expenses;

[Trait("Kind", "Integration")]
public sealed class ExpensesDemoSeedTests
{
    [Fact]
    public async Task Demo_provisions_three_categories_and_the_complete_expense_story()
    {
        var ct = TestContext.Current.CancellationToken;
        var now = new DateTimeOffset(2027, 3, 10, 18, 0, 0, TimeSpan.Zero);
        await using var api = new ApiFactory(
            await TestDatabase.SharedAsync(),
            new FakeTimeProvider(now)
        );
        await using var scope = api.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var created = await services
            .GetRequiredService<IOrganizationFactory>()
            .CreateAsync(
                OrganizationProfile.Demo,
                new NewOrganization
                {
                    Name = "Northstar Labs",
                    TimeZone = TestOrganization.TimeZone,
                    Currency = "USD",
                    DemoEndsAt = now.AddHours(4),
                },
                ct
            );
        using var tenant = services
            .GetRequiredService<TenantContext>()
            .Enter(created.OrganizationId);
        var db = services.GetRequiredService<AppDbContext>();
        Assert.Equal(3, await db.Set<ExpenseCategory>().CountAsync(ct));
        var requests = await db.Set<ExpenseRequest>().ToListAsync(ct);
        Assert.Equal(25, requests.Count);
        Assert.Equal(4, requests.Count(row => row.Status == ExpenseRequestStatus.Waiting));
        Assert.Equal(2, requests.Count(row => row.Status == ExpenseRequestStatus.Approved));
        var trip = Assert.Single(requests, request =>
            string.Equals(
                request.Title,
                "Platform engineering conference",
                StringComparison.Ordinal
            )
        );
        Assert.Equal(ExpenseRequestStatus.Waiting, trip.Status);
        Assert.Equal(
            1486.40m,
            await db.Set<ExpenseItem>()
                .Where(item => item.ExpenseRequestId == trip.Id)
                .SumAsync(item => item.Amount, ct)
        );
        Assert.All(requests, request =>
        {
            Assert.NotEqual(request.EmployeeId, request.DecidedBy);
            Assert.NotEqual(request.EmployeeId, request.PaidBy);
            Assert.True(request.CreatedAt <= now);
        });
    }
}
