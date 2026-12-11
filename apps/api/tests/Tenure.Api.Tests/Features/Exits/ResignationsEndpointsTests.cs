using System.Net;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Features.Exits.Domain;
using Tenure.Api.Features.Exits.Requests;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Exits;

[Trait("Kind", "Integration")]
public sealed class ResignationsEndpointsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "EXIT-01")]
    [Trait("Req", "EXIT-03")]
    [Trait("Req", "EXIT-04")]
    [Trait("Req", "EXIT-05")]
    [Trait("Req", "EXIT-33")]
    public async Task Employee_files_edits_and_withdraws_resignation_while_notifying_admins()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var staff = await org.AddPersonAsync(Ct, "Lina Contributor");
        using var employee = await AuthedClient.ForAsync(staff, Ct);

        using var past = await employee.PostAsJsonAsync(
            "/api/v1/me/exit",
            new FileResignation.Request
            {
                LastWorkingDate = org.Today.AddDays(-1),
                Reason = "Past",
            },
            Ct
        );
        Assert.Equal(HttpStatusCode.BadRequest, past.StatusCode);

        var exit = await ExitsTestData.FileResignationAsync(employee, org.Today.AddDays(14), Ct);
        Assert.Equal(ExitKind.Resignation, exit.Kind);
        Assert.Equal(ExitRequestStatus.Waiting, exit.Status);
        Assert.True(exit.Can.Edit && exit.Can.Withdraw && !exit.Can.Approve);

        await AssertDuplicateRefusedAndAdminNotifiedAsync(org, employee, exit.Id);
        await EditAndWithdrawAsync(org, employee, exit.Id);
    }

    [Fact]
    [Trait("Req", "EXIT-15")]
    public async Task Last_admin_and_last_compensation_holder_cannot_resign()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var soleAdmin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var lastAdminResp = await soleAdmin.PostAsJsonAsync(
            "/api/v1/me/exit",
            new FileResignation.Request
            {
                LastWorkingDate = org.Today.AddDays(10),
                Reason = "Leaving",
            },
            Ct
        );
        await Problems.AssertAsync(lastAdminResp, HttpStatusCode.Conflict, "people.last_admin");

        await org.AddPersonAsync(Ct, "Second Admin", admin: true, compensation: false);
        using var lastCompResp = await soleAdmin.PostAsJsonAsync(
            "/api/v1/me/exit",
            new FileResignation.Request
            {
                LastWorkingDate = org.Today.AddDays(10),
                Reason = "Leaving",
            },
            Ct
        );
        await Problems.AssertAsync(
            lastCompResp,
            HttpStatusCode.Conflict,
            "people.last_compensation_holder"
        );

        await org.AddPersonAsync(Ct, "Third Admin", admin: true, compensation: true);
        var exit = await ExitsTestData.FileResignationAsync(soleAdmin, org.Today.AddDays(10), Ct);
        Assert.Equal(ExitRequestStatus.Waiting, exit.Status);
    }

    private static async Task AssertDuplicateRefusedAndAdminNotifiedAsync(
        TestOrganization org,
        HttpClient employee,
        Guid exitId
    )
    {
        using var duplicate = await employee.PostAsJsonAsync(
            "/api/v1/me/exit",
            new FileResignation.Request
            {
                LastWorkingDate = org.Today.AddDays(20),
                Reason = "Again",
            },
            Ct
        );
        await Problems.AssertAsync(duplicate, HttpStatusCode.Conflict, "common.conflict");

        Assert.True(
            await org.ReadAsync(db =>
                db.Set<Notification>()
                    .AnyAsync(
                        n =>
                            n.RecipientId == org.Admin.Id
                            && n.Type == NotificationKind.ExitSubmitted
                            && n.EntityId == exitId,
                        Ct
                    )
            )
        );
    }

    private static async Task EditAndWithdrawAsync(
        TestOrganization org,
        HttpClient employee,
        Guid exitId
    )
    {
        using var edited = await employee.PutAsJsonAsync(
            $"/api/v1/exits/{exitId}",
            new UpdateExit.Request
            {
                LastWorkingDate = org.Today.AddDays(21),
                Reason = "Updated notice period.",
            },
            Ct
        );
        Assert.Equal(HttpStatusCode.OK, edited.StatusCode);
        var updated = (
            await edited.Content.ReadFromJsonAsync<ExitDetailResponse>(ExitsTestData.Json, Ct)
        )!;
        Assert.Equal(org.Today.AddDays(21), updated.LastWorkingDate);
        Assert.Equal(ExitRequestStatus.Waiting, updated.Status);

        using var withdrawn = await employee.PostAsync(
            $"/api/v1/exits/{exitId}/withdraw",
            null,
            Ct
        );
        Assert.Equal(HttpStatusCode.NoContent, withdrawn.StatusCode);
        Assert.False(
            await org.ReadAsync(db => db.Set<ExitRequest>().AnyAsync(e => e.Id == exitId, Ct))
        );
        Assert.True(
            await org.ReadAsync(db =>
                db.Set<AuditEvent>()
                    .AnyAsync(e => e.EntityId == exitId && e.Action == "exit-request.withdrawn", Ct)
            )
        );
    }
}
