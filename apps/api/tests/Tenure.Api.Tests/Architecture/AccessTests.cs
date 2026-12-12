using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Errors;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// The one access service (04-security.md AUTHZ-06) before any module calls it: who may decide
/// (AUTHZ-10, AUTHZ-11, AUTHZ-13), the sole Admin's own loan payment (AUTHZ-14, D64), no Admin
/// action on oneself (AUTHZ-14), and the scope of a list (AUTHZ-09).
/// </summary>
[Trait("Kind", "Integration")]
public sealed class AccessTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "AUTHZ-10")]
    public async Task Nobody_decides_their_own_request()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        await using var scope = await SignedInScope.EnterAsync(org.Admin, admin: true);
        var access = scope.Services.GetRequiredService<Access>();

        var error = await Assert.ThrowsAsync<DomainException>(() =>
            access.EnsureMayDecideAsync(DecisionKind.Leave, org.Admin.Id, Ct)
        );
        var filed = await Assert.ThrowsAsync<DomainException>(() =>
            access.EnsureMayDecideAsync(DecisionKind.Exit, Guid.NewGuid(), Ct, org.Admin.Id)
        );

        Assert.Equal("leave.own_request", error.Error.Code);
        Assert.Equal("exits.own_request", filed.Error.Code);
        Assert.False(await access.CanDecideAsync(DecisionKind.Leave, org.Admin.Id, Ct));
    }

    [Theory]
    [Trait("Req", "AUTHZ-11")]
    [InlineData(DecisionKind.Leave, true)]
    [InlineData(DecisionKind.AttendanceCorrection, true)]
    [InlineData(DecisionKind.ExpenseClaim, true)]
    [InlineData(DecisionKind.ExpensePayment, false)]
    [InlineData(DecisionKind.Loan, false)]
    [InlineData(DecisionKind.Exit, false)]
    [InlineData(DecisionKind.Document, false)]
    public async Task A_manager_decides_only_the_kinds_open_to_managers(
        DecisionKind kind,
        bool allowed
    )
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var manager = await org.AddPersonAsync(Ct, "Max Manager");
        var report = await org.AddPersonAsync(Ct, "Rae Report", manager: manager);
        await using var scope = await SignedInScope.EnterAsync(manager);
        var access = scope.Services.GetRequiredService<Access>();

        Assert.Equal(allowed, await access.CanDecideAsync(kind, report.Id, Ct));
        if (!allowed)
        {
            var error = await Assert.ThrowsAsync<DomainException>(() =>
                access.EnsureMayDecideAsync(kind, report.Id, Ct)
            );
            Assert.Equal(CommonErrors.Forbidden, error.Error);
        }
    }

    [Fact]
    [Trait("Req", "AUTHZ-11")]
    public async Task A_peer_and_a_manager_s_manager_decide_nothing_an_admin_decides_all()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var top = await org.AddPersonAsync(Ct, "Tia Top");
        var manager = await org.AddPersonAsync(Ct, "Max Manager", manager: top);
        var report = await org.AddPersonAsync(Ct, "Rae Report", manager: manager);
        var peer = await org.AddPersonAsync(Ct, "Pat Peer");

        Assert.False(await CanDecideAsync(peer, DecisionKind.Leave, report.Id));
        Assert.False(await CanDecideAsync(top, DecisionKind.Leave, report.Id));
        Assert.True(await CanDecideAsync(org.Admin, DecisionKind.Leave, report.Id, admin: true));
        Assert.True(await CanDecideAsync(org.Admin, DecisionKind.Loan, report.Id, admin: true));
    }

    [Fact]
    [Trait("Req", "AUTHZ-13")]
    public async Task Eligible_deciders_are_active_admins_and_the_manager_without_the_requester()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var manager = await org.AddPersonAsync(Ct, "Max Manager");
        var report = await org.AddPersonAsync(Ct, "Rae Report", manager: manager);
        var invited = await org.AddPersonAsync(Ct, "Ivy Invited", admin: true, activated: false);
        var suspended = await org.AddPersonAsync(Ct, "Sol Suspended", admin: true);
        var ended = await org.AddPersonAsync(
            Ct,
            "Eve Ended",
            admin: true,
            joiningDate: org.Today.AddYears(-1)
        );
        await org.WriteAsync(
            async (_, db) =>
            {
                (await db.Set<Account>().SingleAsync(a => a.Id == suspended.Id, Ct)).SuspendAccess(
                    org.Api.Clock.GetUtcNow()
                );
                var leaver = await db.Set<Employee>().SingleAsync(e => e.Id == ended.Id, Ct);
                leaver.EndEmployment(org.Today.AddDays(-1), EmploymentEndReason.Resigned);
            },
            Ct
        );
        await using var scope = await SignedInScope.EnterAsync(org.Admin, admin: true);
        var access = scope.Services.GetRequiredService<Access>();

        var leave = await access.EligibleDecidersAsync(DecisionKind.Leave, report.Id, Ct);
        var loan = await access.EligibleDecidersAsync(DecisionKind.Loan, report.Id, Ct);
        var adminsOwn = await access.EligibleDecidersAsync(DecisionKind.Leave, org.Admin.Id, Ct);

        Assert.Equal(new HashSet<Guid>([org.Admin.Id, manager.Id]), leave.ToHashSet());
        Assert.Equal([org.Admin.Id], loan);
        Assert.Empty(adminsOwn);
        Assert.DoesNotContain(invited.Id, leave);
    }

    [Fact]
    [Trait("Req", "AUTHZ-07")]
    public async Task Active_admins_leave_out_invited_suspended_ended_and_non_admin_people()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var second = await org.AddPersonAsync(Ct, "Ada Admin", admin: true);
        await org.AddPersonAsync(Ct, "Sam Staff");
        await org.AddPersonAsync(Ct, "Ivy Invited", admin: true, activated: false);
        var suspended = await org.AddPersonAsync(Ct, "Sol Suspended", admin: true);
        var ended = await org.AddPersonAsync(
            Ct,
            "Eve Ended",
            admin: true,
            joiningDate: org.Today.AddYears(-1)
        );
        await org.WriteAsync(
            async (_, db) =>
            {
                (await db.Set<Account>().SingleAsync(a => a.Id == suspended.Id, Ct)).SuspendAccess(
                    org.Api.Clock.GetUtcNow()
                );
                var leaver = await db.Set<Employee>().SingleAsync(e => e.Id == ended.Id, Ct);
                leaver.EndEmployment(org.Today.AddDays(-1), EmploymentEndReason.Resigned);
            },
            Ct
        );
        await using var scope = await SignedInScope.EnterAsync(org.Admin, admin: true);
        var access = scope.Services.GetRequiredService<Access>();

        var admins = await access.ActiveAdminIds().ToListAsync(Ct);

        Assert.Equal(new HashSet<Guid>([org.Admin.Id, second.Id]), admins.ToHashSet());
    }

    [Fact]
    [Trait("Req", "AUTHZ-14")]
    public async Task The_sole_admin_may_record_their_own_loan_paid_out_and_nothing_else()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        await using (var scope = await SignedInScope.EnterAsync(org.Admin, admin: true))
        {
            var access = scope.Services.GetRequiredService<Access>();

            Assert.True(await access.CanDecideAsync(DecisionKind.LoanPayment, org.Admin.Id, Ct));
            Assert.False(await access.CanDecideAsync(DecisionKind.Loan, org.Admin.Id, Ct));
        }

        await org.AddPersonAsync(Ct, "Al Second", admin: true);
        await using (var scope = await SignedInScope.EnterAsync(org.Admin, admin: true))
        {
            var access = scope.Services.GetRequiredService<Access>();

            Assert.False(await access.CanDecideAsync(DecisionKind.LoanPayment, org.Admin.Id, Ct));
        }
    }

    [Fact]
    [Trait("Req", "AUTHZ-14")]
    public async Task An_admin_action_on_oneself_is_refused()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var other = await org.AddPersonAsync(Ct);
        await using var scope = await SignedInScope.EnterAsync(org.Admin, admin: true);
        var access = scope.Services.GetRequiredService<Access>();

        var error = Assert.Throws<DomainException>(() => access.EnsureNotSelf(org.Admin.Id));
        access.EnsureNotSelf(other.Id);

        Assert.Equal("people.self_change", error.Error.Code);
    }

    [Fact]
    [Trait("Req", "AUTHZ-09")]
    public async Task A_list_scope_returns_only_the_rows_it_covers()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var manager = await org.AddPersonAsync(Ct, "Max Manager");
        var report = await org.AddPersonAsync(Ct, "Rae Report", manager: manager);
        var leaver = await org.AddPersonAsync(
            Ct,
            "Lee Leaver",
            manager: manager,
            joiningDate: org.Today.AddYears(-1)
        );
        var other = await org.AddPersonAsync(Ct, "Oz Other");
        await org.WriteAsync(
            async (_, db) =>
            {
                var row = await db.Set<Employee>().SingleAsync(e => e.Id == leaver.Id, Ct);
                row.EndEmployment(org.Today.AddDays(-1), EmploymentEndReason.Resigned);
            },
            Ct
        );
        await using var scope = await SignedInScope.EnterAsync(manager);
        var access = scope.Services.GetRequiredService<Access>();
        var people = scope.Db.Set<Employee>();

        var me = await access
            .Scope(people, ListScope.Me, e => e.Id)
            .Select(e => e.Id)
            .ToListAsync(Ct);
        var team = await access
            .Scope(people, ListScope.Team, e => e.Id)
            .Select(e => e.Id)
            .ToListAsync(Ct);
        var everyone = await access
            .Scope(people, ListScope.Everyone, e => e.Id)
            .Select(e => e.Id)
            .ToListAsync(Ct);

        Assert.Equal([manager.Id], me);
        Assert.Equal([report.Id], team);
        Assert.Superset(
            new HashSet<Guid>([org.Admin.Id, manager.Id, report.Id, leaver.Id, other.Id]),
            everyone.ToHashSet()
        );
    }

    private static async Task<bool> CanDecideAsync(
        TestPerson caller,
        DecisionKind kind,
        Guid requesterId,
        bool admin = false
    )
    {
        await using var scope = await SignedInScope.EnterAsync(caller, admin);
        return await scope
            .Services.GetRequiredService<Access>()
            .CanDecideAsync(kind, requesterId, Ct);
    }
}
