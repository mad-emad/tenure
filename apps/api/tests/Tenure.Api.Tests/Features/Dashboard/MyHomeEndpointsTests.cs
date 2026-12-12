using System.Net;
using System.Text.Json;
using Tenure.Api.Features.Dashboard;
using Tenure.Api.Features.Exits.Domain;
using Tenure.Api.Features.Hiring.Domain;
using Tenure.Api.Tests.Features.Attendance;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Dashboard;

[Trait("Kind", "Integration")]
public sealed class MyHomeEndpointsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "DASH-22")]
    public async Task My_requests_lists_the_latest_five_waiting_items_with_counts()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var now = org.Api.Clock.GetUtcNow();
        var me = await org.AddPersonAsync(Ct, "Mia Me");
        var other = await org.AddPersonAsync(Ct, "Oli Other");
        await org.AddWaitingLeaveAsync(me, Ct, now.AddDays(-10));
        await org.AddWaitingLeaveAsync(me, Ct, now.AddDays(-9));
        await org.AddWaitingCorrectionAsync(me, Ct, now.AddDays(-8));
        var expense = await org.AddExpenseAsync(me, Ct, now.AddDays(-7));
        await org.AddExpenseAsync(me, Ct, now.AddDays(-11), approved: true);
        var loan = await org.AddWaitingLoanAsync(me, Ct);
        var document = await org.AddWaitingDocumentAsync(me, Ct);
        var resignation = await org.AddExitAsync(me, ExitKind.Resignation, Ct);
        await org.AddWaitingLeaveAsync(other, Ct);

        using var client = await AuthedClient.ForAsync(me, Ct);
        var home = await AttendanceBuilders.GetAsync<GetMyHome.Response>(client, "/api/v1/me/home");

        Assert.Equal(7, home.MyRequestsTotal);
        Assert.Equal(DashboardRules.LatestRequests, home.MyRequests.Count);
        Assert.Equal(
            home.MyRequests.OrderByDescending(r => r.SubmittedAt).Select(r => r.SubmittedAt),
            home.MyRequests.Select(r => r.SubmittedAt)
        );
        Assert.Contains(home.MyRequests, r => r.Id == loan && r.Amount == 500m);
        Assert.Contains(home.MyRequests, r =>
            r.Id == document && string.Equals(r.Title, "Passport", StringComparison.Ordinal)
        );
        Assert.Contains(home.MyRequests, r => r.Id == resignation);
        Assert.Contains(home.MyRequests, r => r.Id == expense);
        Assert.Equal(
            [
                new GetMyHome.RequestCount(RequestKind.LeaveRequest, 2),
                new GetMyHome.RequestCount(RequestKind.AttendanceCorrection, 1),
                new GetMyHome.RequestCount(RequestKind.ExpenseRequest, 1),
                new GetMyHome.RequestCount(RequestKind.Loan, 1),
                new GetMyHome.RequestCount(RequestKind.Resignation, 1),
                new GetMyHome.RequestCount(RequestKind.EmployeeDocument, 1),
            ],
            home.MyRequestCounts
        );
        Assert.Null(home.WaitingForYou);
        Assert.Equal(org.Today, home.Today);
    }

    [Fact]
    [Trait("Req", "DASH-22")]
    [Trait("Req", "EXIT-30")]
    public async Task A_termination_about_me_is_not_one_of_my_requests()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var me = await org.AddPersonAsync(Ct, "Mia Me");
        await org.AddExitAsync(me, ExitKind.Termination, Ct);

        using var client = await AuthedClient.ForAsync(me, Ct);
        var home = await AttendanceBuilders.GetAsync<GetMyHome.Response>(client, "/api/v1/me/home");

        Assert.Equal(0, home.MyRequestsTotal);
        Assert.Empty(home.MyRequests);
    }

    [Fact]
    [Trait("Req", "DASH-25")]
    public async Task Waiting_for_you_counts_the_reports_requests_and_feedback_counts_open_tasks()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var lead = await org.AddPersonAsync(Ct, "Lena Lead");
        var report = await org.AddPersonAsync(Ct, "Rio Report", manager: lead);
        await org.AddWaitingLeaveAsync(report, Ct);
        await org.AddExpenseAsync(report, Ct);
        await org.AddWaitingLoanAsync(report, Ct);
        await org.AddFeedbackTaskAsync(lead, CandidateTaskStatus.NotStarted, Ct);
        await org.AddFeedbackTaskAsync(lead, CandidateTaskStatus.InProgress, Ct);
        await org.AddFeedbackTaskAsync(lead, CandidateTaskStatus.Passed, Ct);

        using var client = await AuthedClient.ForAsync(lead, Ct);
        var home = await AttendanceBuilders.GetAsync<GetMyHome.Response>(client, "/api/v1/me/home");

        Assert.Equal(2, home.WaitingForYou);
        Assert.Equal(2, home.FeedbackRequests);
    }

    [Fact]
    [Trait("Req", "DASH-26")]
    [Trait("Req", "AUTHZ-33")]
    public async Task Celebrations_show_day_and_month_only_to_anyone_signed_in()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var today = org.Today;
        var viewer = await org.AddPersonAsync(Ct, "Val Viewer");
        var kwame = await org.AddPersonAsync(Ct, "Kwame Birthday");
        await org.SetBirthDateAsync(kwame, new DateOnly(1988, today.Month, today.Day), Ct);
        var aisha = await org.AddPersonAsync(
            Ct,
            "Aisha Anniversary",
            joiningDate: today.AddYears(-3).AddDays(3)
        );
        var gone = await org.AddPersonAsync(Ct, "Gus Gone", joiningDate: org.Today.AddYears(-1));
        await org.SetBirthDateAsync(gone, new DateOnly(1980, today.Month, today.Day), Ct);
        await org.EndEmploymentAsync(gone, today.AddDays(-1), Ct);

        using var client = await AuthedClient.ForAsync(viewer, Ct);
        var home = await AttendanceBuilders.GetAsync<GetMyHome.Response>(client, "/api/v1/me/home");

        Assert.Equal(
            [
                new GetMyHome.Celebration(
                    kwame.Id,
                    "Kwame Birthday",
                    null,
                    CelebrationKind.Birthday,
                    today.Month,
                    today.Day
                ),
                new GetMyHome.Celebration(
                    aisha.Id,
                    "Aisha Anniversary",
                    null,
                    CelebrationKind.WorkAnniversary,
                    today.AddDays(3).Month,
                    today.AddDays(3).Day
                ),
            ],
            home.Celebrations
        );

        // The response carries no year, age or years of service (D66).
        using var raw = await client.GetAsync("/api/v1/me/home", Ct);
        Assert.Equal(HttpStatusCode.OK, raw.StatusCode);
        var json = await raw.Content.ReadAsStringAsync(Ct);
        using var parsed = JsonDocument.Parse(json);
        var first = parsed.RootElement.GetProperty("celebrations")[0];
        Assert.Equal(
            ["day", "employeeId", "kind", "month", "name", "pictureUrl"],
            first.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal),
            StringComparer.Ordinal
        );
    }
}
