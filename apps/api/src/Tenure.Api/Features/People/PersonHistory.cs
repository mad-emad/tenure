using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Announcements.Domain;
using Tenure.Api.Features.Assets.Domain;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Documents.Domain;
using Tenure.Api.Features.Exits.Domain;
using Tenure.Api.Features.Expenses.Domain;
using Tenure.Api.Features.Hiring.Domain;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.People.Domain;
using PraiseRow = Tenure.Api.Features.Praise.Domain.Praise;

namespace Tenure.Api.Features.People;

/// <summary>
/// PPL-48: whether a person "has history", the one test "Cancel invitation" applies. Their own
/// shift assignments, pay structure, invitations and the record comments about them are not
/// history.
/// </summary>
public static class PersonHistory
{
    public static async Task<bool> ExistsAsync(AppDbContext db, Guid id, CancellationToken ct) =>
        await db.Set<AttendanceDay>().AnyAsync(x => x.EmployeeId == id, ct)
        || await db.Set<AttendanceCorrection>().AnyAsync(x => x.EmployeeId == id, ct)
        || await db.Set<LeaveRequest>().AnyAsync(x => x.EmployeeId == id, ct)
        || await db.Set<LeaveBalanceAdjustment>().AnyAsync(x => x.EmployeeId == id, ct)
        || await db.Set<ExpenseRequest>().AnyAsync(x => x.EmployeeId == id, ct)
        || await db.Set<Loan>().AnyAsync(x => x.EmployeeId == id, ct)
        || await db.Set<Asset>().AnyAsync(x => x.HolderId == id, ct)
        || await db.Set<AssetHistoryEntry>().AnyAsync(x => x.HolderId == id, ct)
        || await db.Set<EmployeeDocument>().AnyAsync(x => x.EmployeeId == id, ct)
        || await db.Set<ExitRequest>().AnyAsync(x => x.EmployeeId == id || x.FiledById == id, ct)
        || await db.Set<PraiseRow>().AnyAsync(x => x.GiverId == id || x.RecipientId == id, ct)
        || await db.Set<Announcement>().AnyAsync(x => x.AuthorId == id, ct)
        || await db.Set<AnnouncementComment>().AnyAsync(x => x.AuthorId == id, ct)
        || await db.Set<Comment>().AnyAsync(x => x.AuthorId == id, ct)
        || await db.Set<Employee>().AnyAsync(x => x.ReportingManagerId == id, ct)
        || await db.Set<CandidateTask>().AnyAsync(x => x.FeedbackProviderId == id, ct)
        || await db.Set<Candidate>().AnyAsync(x => x.HiredEmployeeId == id, ct);
}
