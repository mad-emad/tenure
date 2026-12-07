using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Attendance.AttendanceCorrections;

/// <summary>
/// The one shape of the three correction lists (own, team, everyone; 04-security.md AUTHZ-09);
/// each endpoint fixes its scope before calling it.
/// </summary>
public static class CorrectionList
{
    public sealed record Item(
        Guid Id,
        PersonName Employee,
        DateOnly Date,
        string Reason,
        ProposedTime ProposedCheckIn,
        ProposedTime ProposedCheckOut,
        AttendanceCorrectionStatus Status,
        DateTimeOffset CreatedAt,
        DateOnly? EmploymentEndsOn
    );

    // A class with init members, because EF Core translates sorts on members it set.
    private sealed class Row
    {
        public Guid Id { get; init; }
        public Guid EmployeeId { get; init; }
        public string Name { get; init; } = "";
        public DateOnly Date { get; init; }
        public string Reason { get; init; } = "";
        public DateTimeOffset ProposedCheckIn { get; init; }
        public DateTimeOffset ProposedCheckOut { get; init; }
        public AttendanceCorrectionStatus Status { get; init; }
        public DateTimeOffset CreatedAt { get; init; }
        public DateOnly? EndDate { get; init; }
    }

    private static readonly SortKeys<Row> Sorts = new("-createdAt")
    {
        ["createdAt"] = r => r.CreatedAt,
        ["date"] = r => r.Date,
        ["name"] = r => r.Name,
    };

    public const string Description = "`q` searches the person's name.";

    public static async Task<PagedResponse<Item>> PageAsync(
        AppDbContext db,
        Access access,
        IQueryable<AttendanceCorrection> scoped,
        AttendanceCorrectionStatus? status,
        PagedRequest paging,
        OrgClock clock,
        CancellationToken ct
    )
    {
        if (status is { } wanted)
        {
            scoped = scoped.Where(c => c.Status == wanted);
        }

        var page = await (
            from c in scoped.AsNoTracking()
            join e in db.Set<Employee>() on c.EmployeeId equals e.Id
            select new Row
            {
                Id = c.Id,
                EmployeeId = c.EmployeeId,
                Name = e.Name,
                Date = c.Date,
                Reason = c.Reason,
                ProposedCheckIn = c.ProposedCheckIn,
                ProposedCheckOut = c.ProposedCheckOut,
                Status = c.Status,
                CreatedAt = c.CreatedAt,
                EndDate = e.EndDate,
            }
        )
            .WhereSearch(paging.Q, r => r.Name)
            .SortBy(paging.Sort, Sorts)
            .ToPagedResponseAsync(paging, ct);

        return new PagedResponse<Item>(
            [
                .. page.Items.Select(r => new Item(
                    r.Id,
                    new PersonName(r.EmployeeId, r.Name),
                    r.Date,
                    r.Reason,
                    ProposedTime.From(r.ProposedCheckIn, clock),
                    ProposedTime.From(r.ProposedCheckOut, clock),
                    r.Status,
                    r.CreatedAt,
                    RequestNotes.EmploymentEndsOn(
                        access,
                        r.EmployeeId,
                        r.Status == AttendanceCorrectionStatus.Waiting,
                        r.EndDate
                    )
                )),
            ],
            page.Total,
            page.Page,
            page.PageSize
        );
    }
}
