using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Compensation.Loans;

/// <summary>
/// One loan with who decided it (none when approved automatically, X-47), who may decide it while
/// it waits, and the actions the caller may take (LOAN-10 to LOAN-19, 05-architecture.md API-25).
/// </summary>
public sealed record LoanResponse(
    Guid Id,
    LoanResponse.Person Employee,
    LoanResponse.Type LoanType,
    decimal Amount,
    string Reason,
    LoanStatus Status,
    DateTimeOffset SubmittedAt,
    LoanResponse.Person? DecidedBy,
    DateTimeOffset? DecidedAt,
    bool ApprovedAutomatically,
    string DecisionNote,
    DateOnly? PaidOutOn,
    DateOnly? CompletedOn,
    IReadOnlyList<LoanResponse.Person> WaitingFor,
    DateOnly? EmploymentEndsOn,
    LoanResponse.Actions Can
)
{
    public sealed record Person(Guid Id, string Name, string EmployeeNumber);

    public sealed record Type(Guid Id, string Name, bool IsActive);

    public sealed record Actions(
        bool Edit,
        bool Withdraw,
        bool Approve,
        bool Reject,
        bool MarkPaidOut,
        bool MarkCompleted
    );

    public static async Task<LoanResponse> LoadAsync(
        AppDbContext db,
        Access access,
        Loan loan,
        CancellationToken ct
    )
    {
        var waiting = loan.Status == LoanStatus.Waiting;
        var deciders = waiting
            ? await access.EligibleDecidersAsync(LoanApproval.Decision, loan.EmployeeId, ct)
            : [];
        var people = await LoadPeopleAsync(db, loan, deciders, ct);
        Person Named(Guid id) =>
            people.TryGetValue(id, out var p)
                ? new(p.Id, p.Name, p.EmployeeNumber)
                : new(id, "", "");

        var type = await db.Set<LoanType>()
            .AsNoTracking()
            .Where(t => t.Id == loan.LoanTypeId)
            .Select(t => new Type(t.Id, t.Name, t.IsActive))
            .SingleAsync(ct);
        var actions = await LoadActionsAsync(access, loan, ct);

        return new LoanResponse(
            loan.Id,
            Named(loan.EmployeeId),
            type,
            loan.Amount,
            loan.Reason,
            loan.Status,
            loan.CreatedAt,
            loan.DecidedBy is { } by ? Named(by) : null,
            loan.DecidedAt,
            loan.WasApprovedAutomatically,
            loan.DecisionNote,
            loan.PaidOutOn,
            loan.CompletedOn,
            [.. deciders.Select(Named).OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase)],
            RequestNotes.EmploymentEndsOn(
                access,
                loan.EmployeeId,
                waiting,
                people.TryGetValue(loan.EmployeeId, out var owner) ? owner.EndDate : null
            ),
            actions
        );
    }

    private sealed record EmployeeSummary(
        Guid Id,
        string Name,
        string EmployeeNumber,
        DateOnly? EndDate
    );

    private static Task<Dictionary<Guid, EmployeeSummary>> LoadPeopleAsync(
        AppDbContext db,
        Loan loan,
        IReadOnlyList<Guid> deciders,
        CancellationToken ct
    )
    {
        var ids = deciders.Append(loan.EmployeeId).ToList();
        if (loan.DecidedBy is { } decider)
        {
            ids.Add(decider);
        }

        return db.Set<Employee>()
            .AsNoTracking()
            .Where(e => ids.Contains(e.Id))
            .Select(e => new EmployeeSummary(e.Id, e.Name, e.EmployeeNumber, e.EndDate))
            .ToDictionaryAsync(e => e.Id, ct);
    }

    private static async Task<Actions> LoadActionsAsync(
        Access access,
        Loan loan,
        CancellationToken ct
    )
    {
        var waiting = loan.Status == LoanStatus.Waiting;
        var self = access.IsSelf(loan.EmployeeId);
        var mayDecide =
            waiting && await access.CanDecideAsync(LoanApproval.Decision, loan.EmployeeId, ct);
        var mayRecord =
            loan.Status is LoanStatus.Approved or LoanStatus.PaidOut
            && await access.CanDecideAsync(LoanApproval.Payment, loan.EmployeeId, ct)
            && (!self || loan.WasApprovedAutomatically);

        return new Actions(
            waiting && self,
            waiting && self,
            mayDecide,
            mayDecide,
            mayRecord && loan.Status == LoanStatus.Approved,
            mayRecord && loan.Status == LoanStatus.PaidOut
        );
    }
}
