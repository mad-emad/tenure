using System.Net;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Features.Exits.Domain;
using Tenure.Api.Features.Exits.Requests;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Exits;

[Trait("Kind", "Integration")]
public sealed class TerminationsEndpointsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "EXIT-02")]
    [Trait("Req", "EXIT-10")]
    [Trait("Req", "EXIT-30")]
    [Trait("Req", "EXIT-33")]
    public async Task Termination_is_hidden_from_target_and_decided_only_by_another_admin()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var secondAdmin = await org.AddPersonAsync(Ct, "Second Admin", admin: true);
        var staff = await org.AddPersonAsync(Ct, "Target Employee");
        using var proposer = await AuthedClient.ForAsync(org.Admin, Ct);
        using var decider = await AuthedClient.ForAsync(secondAdmin, Ct);
        using var target = await AuthedClient.ForAsync(staff, Ct);

        await AssertSelfTerminationRefusedAsync(org, proposer);
        var term = await ExitsTestData.FileTerminationAsync(
            proposer,
            staff.Id,
            org.Today.AddDays(7),
            Ct,
            discussed: false
        );
        Assert.Equal(ExitRequestStatus.Waiting, term.Status);
        Assert.False(term.DiscussedWithEmployee);

        await AssertHiddenFromTargetAsync(target, term.Id, org.Today.AddDays(5));
        await ApproveByOtherAdminAndVerifyNotificationsAsync(
            org,
            proposer,
            decider,
            staff.Id,
            term.Id
        );
    }

    private static async Task AssertSelfTerminationRefusedAsync(
        TestOrganization org,
        HttpClient proposer
    )
    {
        using var selfTerm = await proposer.PostAsJsonAsync(
            "/api/v1/exits",
            new FileTermination.Request
            {
                EmployeeId = org.Admin.Id,
                LastWorkingDate = org.Today.AddDays(7),
                Reason = "Self",
                DiscussedWithEmployee = true,
            },
            Ct
        );
        await Problems.AssertAsync(selfTerm, HttpStatusCode.Forbidden, "people.self_change");
    }

    private static async Task AssertHiddenFromTargetAsync(
        HttpClient target,
        Guid exitId,
        DateOnly lastWorkingDate
    )
    {
        using var myResp = await target.GetAsync("/api/v1/me/exit", Ct);
        var my = (await myResp.Content.ReadFromJsonAsync<MyExitResponse>(ExitsTestData.Json, Ct))!;
        Assert.Null(my.Current);
        Assert.Empty(my.History);
        // EXIT-04 vs EXIT-30: the one-Waiting-request rule refuses the resignation, but names no
        // field and so says nothing about the hidden termination; the form shows its own error.
        Assert.True(my.CanFileResignation);
        using var resign = await target.PostAsJsonAsync(
            "/api/v1/me/exit",
            new FileResignation.Request { LastWorkingDate = lastWorkingDate, Reason = "Leaving." },
            Ct
        );
        var refusal = await Problems.AssertAsync(
            resign,
            HttpStatusCode.Conflict,
            "common.conflict"
        );
        Assert.False(refusal.TryGetProperty("field", out _));

        using var direct = await target.GetAsync($"/api/v1/exits/{exitId}", Ct);
        Assert.Equal(HttpStatusCode.Forbidden, direct.StatusCode);
    }

    private static async Task ApproveByOtherAdminAndVerifyNotificationsAsync(
        TestOrganization org,
        HttpClient proposer,
        HttpClient decider,
        Guid staffId,
        Guid exitId
    )
    {
        using var selfApprove = await proposer.PostAsJsonAsync(
            $"/api/v1/exits/{exitId}/approve",
            new ApproveExit.Request(),
            Ct
        );
        await Problems.AssertAsync(selfApprove, HttpStatusCode.Forbidden, "exits.own_request");

        using var approved = await decider.PostAsJsonAsync(
            $"/api/v1/exits/{exitId}/approve",
            new ApproveExit.Request { Note = "Confirmed." },
            Ct
        );
        Assert.Equal(HttpStatusCode.OK, approved.StatusCode);

        var targetNotified = await org.ReadAsync(db =>
            db.Set<Notification>().AnyAsync(n => n.RecipientId == staffId, Ct)
        );
        Assert.False(targetNotified);

        var proposerNotified = await org.ReadAsync(db =>
            db.Set<Notification>()
                .AnyAsync(
                    n =>
                        n.RecipientId == org.Admin.Id
                        && n.Type == NotificationKind.ExitDecided
                        && n.EntityId == exitId,
                    Ct
                )
        );
        Assert.True(proposerNotified);
    }
}
