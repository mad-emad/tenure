using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Documents.Domain;
using Tenure.Api.Features.Exits.Domain;
using Tenure.Api.Features.Expenses.Domain;
using Tenure.Api.Features.Hiring.Domain;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Dashboard;

/// <summary>
/// The rows the dashboard reads, written straight through the application's context in the state
/// a card needs. Each request may be given the instant it was filed, so the order is known.
/// </summary>
public static class DashboardBuilders
{
    public static async Task<Guid> AddWaitingLeaveAsync(
        this TestOrganization org,
        TestPerson person,
        CancellationToken ct,
        DateTimeOffset? submittedAt = null,
        string policyName = "Annual leave"
    )
    {
        var policy = LeavePolicy.Unpaid($"{policyName} {Guid.NewGuid():N}"[..40], org.Today);
        var request = new LeaveRequest(
            person.Id,
            policy.Id,
            org.Today.AddDays(7),
            org.Today.AddDays(8),
            "Family visit"
        );
        await org.WriteAsync(
            (_, db) =>
            {
                db.AddRange(policy, request);
                return Task.CompletedTask;
            },
            ct
        );
        await org.BackdateAsync<LeaveRequest>(request.Id, submittedAt, ct);
        return request.Id;
    }

    public static async Task<Guid> AddWaitingCorrectionAsync(
        this TestOrganization org,
        TestPerson person,
        CancellationToken ct,
        DateTimeOffset? submittedAt = null
    )
    {
        var date = org.Today.AddDays(-1);
        var now = org.Api.Clock.GetUtcNow();
        var correction = new AttendanceCorrection(
            person.Id,
            date,
            "Forgot to check out",
            now.AddDays(-1).AddHours(-8),
            now.AddDays(-1)
        );
        await org.WriteAsync(
            (_, db) =>
            {
                db.Add(correction);
                return Task.CompletedTask;
            },
            ct
        );
        await org.BackdateAsync<AttendanceCorrection>(correction.Id, submittedAt, ct);
        return correction.Id;
    }

    public static async Task<Guid> AddExpenseAsync(
        this TestOrganization org,
        TestPerson person,
        CancellationToken ct,
        DateTimeOffset? submittedAt = null,
        bool approved = false
    )
    {
        var category = new ExpenseCategory($"Travel {Guid.NewGuid():N}"[..30], "");
        var request = new ExpenseRequest(person.Id, "Client visit");
        await org.WriteAsync(
            (_, db) =>
            {
                db.AddRange(
                    category,
                    request,
                    new ExpenseItem(request.Id, category.Id, "Train", org.Today, 40.5m),
                    new ExpenseItem(request.Id, category.Id, "Hotel", org.Today, 100m)
                );
                if (approved)
                {
                    request.Approve(org.Admin.Id, org.Api.Clock.GetUtcNow(), null);
                }

                return Task.CompletedTask;
            },
            ct
        );
        await org.BackdateAsync<ExpenseRequest>(request.Id, submittedAt, ct);
        return request.Id;
    }

    public static async Task<Guid> AddWaitingLoanAsync(
        this TestOrganization org,
        TestPerson person,
        CancellationToken ct
    )
    {
        var type = new LoanType($"Advance {Guid.NewGuid():N}"[..30], "");
        var loan = new Loan(person.Id, type.Id, 500m, "Moving house");
        await org.WriteAsync(
            (_, db) =>
            {
                db.AddRange(type, loan);
                return Task.CompletedTask;
            },
            ct
        );
        return loan.Id;
    }

    public static async Task<Guid> AddWaitingDocumentAsync(
        this TestOrganization org,
        TestPerson person,
        CancellationToken ct
    )
    {
        var folder = new DocumentFolder(
            DocumentFolderKind.Employee,
            $"Folder {Guid.NewGuid():N}"[..30],
            ""
        );
        var type = new DocumentType(folder.Id, "Passport", "");
        var document = new EmployeeDocument(person.Id, type.Id, null);
        await org.WriteAsync(
            (_, db) =>
            {
                db.AddRange(folder, type, document);
                return Task.CompletedTask;
            },
            ct
        );
        return document.Id;
    }

    public static async Task<Guid> AddExitAsync(
        this TestOrganization org,
        TestPerson person,
        ExitKind kind,
        CancellationToken ct
    )
    {
        var exit = new ExitRequest(
            person.Id,
            kind == ExitKind.Resignation ? person.Id : org.Admin.Id,
            kind,
            org.Today.AddDays(30),
            "Moving abroad",
            true
        );
        await org.WriteAsync(
            (_, db) =>
            {
                db.Add(exit);
                return Task.CompletedTask;
            },
            ct
        );
        return exit.Id;
    }

    public static Task AddFeedbackTaskAsync(
        this TestOrganization org,
        TestPerson provider,
        CandidateTaskStatus status,
        CancellationToken ct
    ) =>
        org.WriteAsync(
            (_, db) =>
            {
                var candidate = new Candidate("Casey Candidate", "casey@example.test");
                var task = new CandidateTask(
                    candidate.Id,
                    "Team interview",
                    "",
                    org.Today,
                    org.Today.AddDays(2),
                    provider.Id
                );
                if (status is not CandidateTaskStatus.NotStarted)
                {
                    task.RecordFeedback(status, "Notes");
                }

                db.AddRange(candidate, task);
                return Task.CompletedTask;
            },
            ct
        );

    public static Task SetBirthDateAsync(
        this TestOrganization org,
        TestPerson person,
        DateOnly birthDate,
        CancellationToken ct
    ) =>
        org.WriteAsync(
            async (_, db) =>
            {
                var employee = await db.Set<Employee>().SingleAsync(e => e.Id == person.Id, ct);
                employee.ChangePersonalDetails(null, birthDate, "", null);
            },
            ct
        );

    public static Task EndEmploymentAsync(
        this TestOrganization org,
        TestPerson person,
        DateOnly endDate,
        CancellationToken ct
    ) =>
        org.WriteAsync(
            async (_, db) =>
            {
                var employee = await db.Set<Employee>().SingleAsync(e => e.Id == person.Id, ct);
                employee.EndEmployment(endDate, EmploymentEndReason.Resigned);
            },
            ct
        );

    /// <summary>An invitation link for an Invited person, open or already expired.</summary>
    public static Task AddInvitationAsync(
        this TestOrganization org,
        TestPerson person,
        CancellationToken ct,
        bool expired = false
    ) =>
        org.WriteAsync(
            async (_, db) =>
            {
                var account = await db.Set<Account>().SingleAsync(a => a.Id == person.Id, ct);
                var issued = org.Api.Clock.GetUtcNow().AddDays(expired ? -30 : 0);
                db.Add(AccountToken.Create(account, TokenPurpose.Invitation, issued).Row);
            },
            ct
        );

    private static async Task BackdateAsync<T>(
        this TestOrganization org,
        Guid id,
        DateTimeOffset? submittedAt,
        CancellationToken ct
    )
        where T : class
    {
        if (submittedAt is not { } at)
        {
            return;
        }

        await org.WriteAsync(
            async (_, db) =>
            {
                var row = await db.Set<T>().SingleAsync(r => EF.Property<Guid>(r, "Id") == id, ct);
                db.Entry(row).Property<DateTimeOffset>(nameof(IAudited.CreatedAt)).CurrentValue =
                    at;
            },
            ct
        );
    }
}
