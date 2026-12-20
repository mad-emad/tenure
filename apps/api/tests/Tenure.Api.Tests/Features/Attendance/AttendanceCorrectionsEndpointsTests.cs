using System.Net;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Attendance;
using Tenure.Api.Features.Attendance.AttendanceCorrections;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;
using static Tenure.Api.Tests.Features.Attendance.AttendanceBuilders;

namespace Tenure.Api.Tests.Features.Attendance;

/// <summary>
/// Attendance corrections: filing, deciding, withdrawing and the automatic approval when nobody
/// else may decide (02-rules/attendance.md ATT-50 to ATT-55, 04-security.md AUTHZ-10, X-47).
/// </summary>
[Trait("Kind", "Integration")]
public sealed class AttendanceCorrectionsEndpointsTests(TestHost host)
{
    private const string Mine = "/api/v1/me/attendance-corrections";
    private const string Corrections = "/api/v1/attendance-corrections";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "ATT-55")]
    public async Task The_manager_approves_and_the_proposed_times_replace_the_day()
    {
        var (org, morgan, riley) = await TeamAsync();
        await org.AddPunchesAsync(riley, Monday, "09:04-", Ct);
        using var self = await AuthedClient.ForAsync(riley, Ct);
        using var manager = await AuthedClient.ForAsync(morgan, Ct);

        using var filed = await FileAsync(self, Monday, "09:04", "17:10");
        var waiting = await ReadAsync<CorrectionResponse>(filed, HttpStatusCode.Created);
        Assert.Equal(
            (AttendanceCorrectionStatus.Waiting, true),
            (waiting.Status, waiting.Can.Withdraw)
        );
        Assert.Equal(
            [PunchSource.Self],
            (await org.PunchesAsync(riley, Monday)).Select(p => p.Source)
        );
        Assert.Equal([morgan.Id], await RecipientsAsync(org, NotificationKind.CorrectionSubmitted));
        var seen = await GetAsync<CorrectionResponse>(manager, $"{Corrections}/{waiting.Id}");
        Assert.Equal((true, true, false), (seen.Can.Approve, seen.Can.Reject, seen.Can.Withdraw));
        Assert.Single(seen.CurrentPunches);

        using var approved = await PostAsync(
            manager,
            $"{Corrections}/{waiting.Id}/approve",
            new { }
        );
        var decided = await ReadAsync<CorrectionResponse>(approved, HttpStatusCode.OK);

        Assert.Equal(
            (AttendanceCorrectionStatus.Approved, morgan.Id),
            (decided.Status, decided.DecidedBy!.Id)
        );
        Assert.Equal(
            [
                (PunchKind.CheckIn, At(Monday, "09:04"), PunchSource.Correction),
                (PunchKind.CheckOut, At(Monday, "17:10"), PunchSource.Correction),
            ],
            await org.PunchesAsync(riley, Monday)
        );
        Assert.Equal([riley.Id], await RecipientsAsync(org, NotificationKind.CorrectionDecided));
        Assert.Equal(["approved"], await DecisionsAsync(org));
        Assert.Equal(
            ["attendance-correction.created", "attendance-correction.approved"],
            await org.ActionsAsync(waiting.Id)
        );
        using var again = await PostAsync(manager, $"{Corrections}/{waiting.Id}/approve", new { });
        await Problems.AssertAsync(again, HttpStatusCode.Conflict, "common.state_changed");
    }

    [Fact]
    [Trait("Req", "ATT-54")]
    public async Task A_rejection_needs_a_note_and_leaves_the_day_unchanged()
    {
        var (org, _, riley) = await TeamAsync();
        using var self = await AuthedClient.ForAsync(riley, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var filed = await FileAsync(self, Monday, "09:00", "17:00");
        var id = (await ReadAsync<CorrectionResponse>(filed, HttpStatusCode.Created)).Id;

        using var noNote = await PostAsync(admin, $"{Corrections}/{id}/reject", new { });
        await Problems.AssertAsync(noNote, HttpStatusCode.BadRequest, "common.validation_failed");
        using var rejected = await PostAsync(
            admin,
            $"{Corrections}/{id}/reject",
            new { note = "The door log shows 10:30." }
        );
        var decided = await ReadAsync<CorrectionResponse>(rejected, HttpStatusCode.OK);

        Assert.Equal(
            (AttendanceCorrectionStatus.Rejected, "The door log shows 10:30."),
            (decided.Status, decided.DecisionNote)
        );
        Assert.Empty(await org.PunchesAsync(riley, Monday));
        Assert.Equal(["rejected"], await DecisionsAsync(org));
    }

    [Fact]
    [Trait("Req", "AUTHZ-10")]
    public async Task Nobody_decides_their_own_correction_and_only_the_requester_withdraws()
    {
        var (org, morgan, riley) = await TeamAsync();
        using var self = await AuthedClient.ForAsync(riley, Ct);
        using var manager = await AuthedClient.ForAsync(morgan, Ct);
        using var stranger = await AuthedClient.ForAsync(
            await org.AddStaffAsync(Ct, "Sky Stranger"),
            Ct
        );
        using var filed = await FileAsync(self, Monday, "09:00", "17:00");
        var id = (await ReadAsync<CorrectionResponse>(filed, HttpStatusCode.Created)).Id;

        using var own = await PostAsync(self, $"{Corrections}/{id}/approve", new { });
        await Problems.AssertAsync(own, HttpStatusCode.Forbidden, "attendance.own_request");
        using var notTheirs = await PostAsync(stranger, $"{Corrections}/{id}/approve", new { });
        await Problems.AssertAsync(notTheirs, HttpStatusCode.Forbidden, "common.forbidden");
        using var unseen = await stranger.GetAsync($"{Corrections}/{id}", Ct);
        await Problems.AssertAsync(unseen, HttpStatusCode.Forbidden, "common.forbidden");
        using var byManager = await manager.PostAsync($"{Corrections}/{id}/withdraw", null, Ct);
        await Problems.AssertAsync(byManager, HttpStatusCode.Forbidden, "common.forbidden");

        using var withdrawn = await self.PostAsync($"{Corrections}/{id}/withdraw", null, Ct);
        Assert.Equal(HttpStatusCode.NoContent, withdrawn.StatusCode);
        // A withdrawn correction is deleted (ATT-56, X-41).
        using var twice = await self.PostAsync($"{Corrections}/{id}/withdraw", null, Ct);
        await Problems.AssertAsync(twice, HttpStatusCode.NotFound, "common.not_found");
    }

    [Fact]
    [Trait("Req", "ATT-51")]
    public async Task Filing_is_refused_when_the_proposed_day_would_break_a_rule_naming_the_field()
    {
        var (org, _, riley) = await TeamAsync();
        var away = await org.AddStaffAsync(Ct, "Lee Leave");
        await org.AddApprovedLeaveAsync(away, Monday, Ct);
        using var self = await AuthedClient.ForAsync(riley, Ct);
        using var onLeave = await AuthedClient.ForAsync(away, Ct);

        using var reversed = await FileAsync(self, Monday, "17:00", "09:00");
        var sequence = await Problems.AssertAsync(
            reversed,
            HttpStatusCode.UnprocessableEntity,
            "attendance.invalid_sequence"
        );
        Assert.Equal("checkOutTime", sequence.GetProperty("field").GetString());
        using var elsewhere = await FileAsync(
            self,
            Monday,
            "09:00",
            "17:00",
            checkInDate: Tuesday,
            checkOutDate: Tuesday
        );
        var outside = await Problems.AssertAsync(
            elsewhere,
            HttpStatusCode.UnprocessableEntity,
            "attendance.punch_outside_work_date"
        );
        Assert.Equal("checkInDate", outside.GetProperty("field").GetString());
        using var lateOut = await FileAsync(self, Monday, "09:00", "17:00", checkOutDate: Tuesday);
        var outsideOut = await Problems.AssertAsync(
            lateOut,
            HttpStatusCode.UnprocessableEntity,
            "attendance.punch_outside_work_date"
        );
        Assert.Equal("checkOutDate", outsideOut.GetProperty("field").GetString());
        using var leave = await FileAsync(onLeave, Monday, "09:00", "17:00");
        await Problems.AssertAsync(leave, HttpStatusCode.Conflict, "attendance.leave_day");
        using var first = await FileAsync(self, Monday, "09:00", "17:00");
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        using var second = await FileAsync(self, Monday, "09:30", "17:30");
        var taken = await Problems.AssertAsync(second, HttpStatusCode.Conflict, "common.conflict");
        Assert.Equal("date", taken.GetProperty("field").GetString());
    }

    [Fact]
    [Trait("Req", "ATT-51")]
    public async Task Filing_a_time_later_than_now_names_the_later_field()
    {
        var (_, _, riley) = await TeamAsync();
        using var self = await AuthedClient.ForAsync(riley, Ct);

        // It is 05:00 on Wednesday.
        using var future = await FileAsync(self, Monday.AddDays(2), "03:00", "07:00");
        var later = await Problems.AssertAsync(
            future,
            HttpStatusCode.UnprocessableEntity,
            "attendance.punch_in_future"
        );
        Assert.Equal("checkOutTime", later.GetProperty("field").GetString());
        using var bothLater = await FileAsync(self, Monday.AddDays(2), "06:00", "07:00");
        var laterIn = await Problems.AssertAsync(
            bothLater,
            HttpStatusCode.UnprocessableEntity,
            "attendance.punch_in_future"
        );
        Assert.Equal("checkInTime", laterIn.GetProperty("field").GetString());
    }

    [Fact]
    [Trait("Req", "SHF-41")]
    public async Task A_weekend_day_takes_a_correction_because_work_on_it_counts()
    {
        var (org, _, riley) = await TeamAsync();
        var sundayToThursday = await org.AddShiftAsync(
            "Sun-Thu",
            "08:00",
            "16:00",
            Ct,
            [0, 1, 2, 3, 4]
        );
        await org.AssignShiftAsync(riley, sundayToThursday, new DateOnly(2027, 3, 1), Ct);
        using var self = await AuthedClient.ForAsync(riley, Ct);

        var friday = new DateOnly(2027, 3, 5);
        using var filed = await FileAsync(self, friday, "10:00", "14:00");

        var waiting = await ReadAsync<CorrectionResponse>(filed, HttpStatusCode.Created);
        Assert.Equal(AttendanceCorrectionStatus.Waiting, waiting.Status);
    }

    [Fact]
    [Trait("Req", "ATT-53")]
    public async Task Approval_is_refused_when_the_day_became_leave_after_filing()
    {
        var (org, morgan, riley) = await TeamAsync();
        using var self = await AuthedClient.ForAsync(riley, Ct);
        using var manager = await AuthedClient.ForAsync(morgan, Ct);
        using var filed = await FileAsync(self, Monday, "09:00", "17:00");
        var id = (await ReadAsync<CorrectionResponse>(filed, HttpStatusCode.Created)).Id;
        await org.AddApprovedLeaveAsync(riley, Monday, Ct);

        using var approved = await PostAsync(manager, $"{Corrections}/{id}/approve", new { });

        await Problems.AssertAsync(
            approved,
            HttpStatusCode.Conflict,
            "attendance.correction_conflict"
        );
        Assert.Empty(await org.PunchesAsync(riley, Monday));
    }

    [Fact]
    [Trait("Req", "X-47")]
    public async Task The_sole_admin_s_own_correction_is_approved_automatically()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var ada = await AuthedClient.ForAsync(org.Admin, Ct);
        // Ada joined and got "Standard" today, Wednesday; it is 05:00, so the times are early.
        using var filed = await FileAsync(ada, org.Today, "03:00", "04:30");
        var correction = await ReadAsync<CorrectionResponse>(filed, HttpStatusCode.Created);

        Assert.Equal(
            (AttendanceCorrectionStatus.Approved, null),
            (correction.Status, correction.DecidedBy)
        );
        Assert.Equal(AttendanceRules.AutoApprovalNote, correction.DecisionNote);
        Assert.Equal(
            ["attendance-correction.created", "approval.auto-approved"],
            await org.ActionsAsync(correction.Id)
        );
        Assert.Equal(2, (await org.PunchesAsync(org.Admin, org.Today)).Count);
    }

    [Fact]
    [Trait("Req", "X-47")]
    public async Task The_daily_task_approves_a_waiting_correction_nobody_can_decide_any_more()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var correction = new AttendanceCorrection(
            org.Admin.Id,
            org.Today,
            "Badge reader was down",
            At(org.Today, "03:00"),
            At(org.Today, "04:30")
        );
        await org.WriteAsync(
            (_, db) =>
            {
                db.Add(correction);
                return Task.CompletedTask;
            },
            Ct
        );

        await AttendanceTasks.RunDailyAsync(org, Ct);
        await AttendanceTasks.RunDailyAsync(org, Ct);

        var status = await org.ReadAsync(db =>
            db.Set<AttendanceCorrection>()
                .Where(c => c.Id == correction.Id)
                .Select(c => c.Status)
                .SingleAsync(Ct)
        );
        Assert.Equal(AttendanceCorrectionStatus.Approved, status);
        Assert.Equal(["approval.auto-approved"], await org.ActionsAsync(correction.Id));
    }

    [Fact]
    [Trait("Req", "AUTHZ-09")]
    public async Task Each_list_has_its_scope()
    {
        var (org, morgan, riley) = await TeamAsync();
        var sky = await org.AddStaffAsync(Ct, "Sky Stranger");
        using var self = await AuthedClient.ForAsync(riley, Ct);
        using var other = await AuthedClient.ForAsync(sky, Ct);
        using var manager = await AuthedClient.ForAsync(morgan, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var first = await FileAsync(self, Monday, "09:00", "17:00");
        using var second = await FileAsync(other, Tuesday, "09:00", "17:00");

        var mine = await GetAsync<PagedResponse<CorrectionList.Item>>(self, Mine);
        var team = await GetAsync<PagedResponse<CorrectionList.Item>>(
            manager,
            "/api/v1/team/attendance-corrections"
        );
        var all = await GetAsync<PagedResponse<CorrectionList.Item>>(
            admin,
            $"{Corrections}?status=waiting"
        );

        Assert.Equal([riley.Id], mine.Items.Select(i => i.Employee.Id));
        Assert.Equal([riley.Id], team.Items.Select(i => i.Employee.Id));
        Assert.Equal(2, all.Total);
    }

    [Fact]
    [Trait("Req", "API-61")]
    public async Task Each_list_filters_by_the_camel_case_status()
    {
        var (org, morgan, riley) = await TeamAsync();
        using var self = await AuthedClient.ForAsync(riley, Ct);
        using var manager = await AuthedClient.ForAsync(morgan, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var first = await FileAsync(self, Monday, "09:00", "17:00");
        using var second = await FileAsync(self, Tuesday, "09:00", "17:00");
        var approved = await ReadAsync<CorrectionResponse>(first, HttpStatusCode.Created);
        var waiting = await ReadAsync<CorrectionResponse>(second, HttpStatusCode.Created);
        using var decided = await PostAsync(
            manager,
            $"{Corrections}/{approved.Id}/approve",
            new { }
        );
        Assert.Equal(HttpStatusCode.OK, decided.StatusCode);

        var all = await GetAsync<PagedResponse<CorrectionList.Item>>(
            admin,
            $"{Corrections}?status=waiting"
        );
        var mine = await GetAsync<PagedResponse<CorrectionList.Item>>(
            self,
            $"{Mine}?status=approved"
        );
        var team = await GetAsync<PagedResponse<CorrectionList.Item>>(
            manager,
            "/api/v1/team/attendance-corrections?status=waiting"
        );
        using var number = await admin.GetAsync($"{Corrections}?status=0", Ct);

        Assert.Equal([waiting.Id], all.Items.Select(i => i.Id));
        Assert.Equal([approved.Id], mine.Items.Select(i => i.Id));
        Assert.Equal([waiting.Id], team.Items.Select(i => i.Id));
        await Problems.AssertAsync(number, HttpStatusCode.BadRequest, "common.malformed_request");
    }

    [Fact]
    [Trait("Req", "PPL-83")]
    public async Task Approvers_see_when_a_waiting_requester_s_employment_ends()
    {
        var (org, morgan, riley) = await TeamAsync();
        using var self = await AuthedClient.ForAsync(riley, Ct);
        using var manager = await AuthedClient.ForAsync(morgan, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var first = await FileAsync(self, Monday, "09:00", "17:00");
        using var second = await FileAsync(self, Tuesday, "09:00", "17:00");
        var decided = await ReadAsync<CorrectionResponse>(first, HttpStatusCode.Created);
        var waiting = await ReadAsync<CorrectionResponse>(second, HttpStatusCode.Created);
        using var approved = await PostAsync(
            manager,
            $"{Corrections}/{decided.Id}/approve",
            new { }
        );
        Assert.Equal(HttpStatusCode.OK, approved.StatusCode);
        var endsOn = org.Today.AddDays(14);
        await org.WriteAsync(
            async (_, db) =>
                (await db.Set<Employee>().SingleAsync(e => e.Id == riley.Id, Ct)).EndEmployment(
                    endsOn,
                    EmploymentEndReason.Resigned
                ),
            Ct
        );

        var seen = await GetAsync<CorrectionResponse>(manager, $"{Corrections}/{waiting.Id}");
        var listed = await GetAsync<PagedResponse<CorrectionList.Item>>(admin, Corrections);
        var team = await GetAsync<PagedResponse<CorrectionList.Item>>(
            manager,
            "/api/v1/team/attendance-corrections"
        );
        var own = await GetAsync<CorrectionResponse>(self, $"{Corrections}/{waiting.Id}");
        var mine = await GetAsync<PagedResponse<CorrectionList.Item>>(self, Mine);
        var done = await GetAsync<CorrectionResponse>(manager, $"{Corrections}/{decided.Id}");

        Assert.Equal(endsOn, seen.EmploymentEndsOn);
        Assert.Equal(
            [(waiting.Id, endsOn), (decided.Id, null)],
            listed.Items.OrderByDescending(i => i.Date).Select(i => (i.Id, i.EmploymentEndsOn))
        );
        Assert.Equal(
            [endsOn, null],
            team.Items.OrderByDescending(i => i.Date).Select(i => i.EmploymentEndsOn)
        );
        // The requester knows their own end date, and a decided request needs no decider.
        Assert.Null(own.EmploymentEndsOn);
        Assert.All(mine.Items, i => Assert.Null(i.EmploymentEndsOn));
        Assert.Null(done.EmploymentEndsOn);
    }

    private async Task<(TestOrganization Org, TestPerson Morgan, TestPerson Riley)> TeamAsync()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var morgan = await org.AddStaffAsync(Ct, "Morgan Manager");
        var riley = await org.AddStaffAsync(Ct, "Riley Report", manager: morgan);
        return (org, morgan, riley);
    }

    private static Task<HttpResponseMessage> FileAsync(
        HttpClient client,
        DateOnly date,
        string checkIn,
        string checkOut,
        DateOnly? checkInDate = null,
        DateOnly? checkOutDate = null
    ) =>
        PostAsync(
            client,
            Mine,
            new
            {
                date,
                checkInDate = checkInDate ?? date,
                checkInTime = TimeOnly.Parse(
                    checkIn,
                    System.Globalization.CultureInfo.InvariantCulture
                ),
                checkOutDate = checkOutDate ?? date,
                checkOutTime = TimeOnly.Parse(
                    checkOut,
                    System.Globalization.CultureInfo.InvariantCulture
                ),
                reason = "Badge reader was down",
            }
        );

    // The decision the person reads in a "correction decided" notification (NTF-04).
    private static async Task<List<string?>> DecisionsAsync(TestOrganization org) =>
        (
            await org.ReadAsync(db =>
                db.Set<Notification>()
                    .Where(n => n.Type == NotificationKind.CorrectionDecided)
                    .Select(n => n.DisplayValues)
                    .ToListAsync(Ct)
            )
        )
            .Select(values =>
                System
                    .Text.Json.JsonElement.Parse(values)
                    .TryGetProperty("decision", out var decision)
                    ? decision.GetString()
                    : null
            )
            .ToList();

    private static Task<List<Guid>> RecipientsAsync(TestOrganization org, NotificationKind kind) =>
        org.ReadAsync(db =>
            db.Set<Notification>()
                .Where(n => n.Type == kind)
                .Select(n => n.RecipientId)
                .ToListAsync(Ct)
        );
}
