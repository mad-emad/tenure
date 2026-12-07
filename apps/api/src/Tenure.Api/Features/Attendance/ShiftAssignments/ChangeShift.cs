using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Attendance.ShiftAssignments;

/// <summary>
/// <c>POST /api/v1/shift-assignments</c>: "Change shift". An Admin puts people (chosen by name, or
/// everyone currently in a department or a company) on a shift from a date; a change already on
/// that date has its shift replaced. All changes are written in one transaction, with one audit
/// event and one notification per person (02-rules/shifts-and-holidays.md SHF-22, SHF-23).
/// </summary>
public static class ChangeShift
{
    public const int MaxPeople = 500;

    public sealed record Request
    {
        [Required]
        public required Guid? ShiftId { get; init; }

        [Required]
        public required DateOnly? StartsOn { get; init; }

        [MaxLength(MaxPeople)]
        public IReadOnlyList<Guid>? EmployeeIds { get; init; }

        /// <summary>Adds everyone currently in the department whose employment has not ended.</summary>
        public Guid? DepartmentId { get; init; }

        /// <summary>Adds everyone currently in the company whose employment has not ended.</summary>
        public Guid? CompanyId { get; init; }

        [StringLength(ShiftAssignment.NoteMaxLength)]
        public string? Note
        {
            get;
            init => field = TextInput.Clean(value);
        }
    }

    public sealed record Response(Guid ShiftId, DateOnly StartsOn, IReadOnlyList<Guid> EmployeeIds);

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("", Handle)
            .WithName(nameof(ChangeShift))
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<Response>> Handle(
        Request request,
        AppDbContext db,
        OrgClock clock,
        IActivityLog activity,
        INotifier notifier,
        CancellationToken ct
    )
    {
        var shift = await db.RequireReferenceAsync<Shift>(request.ShiftId!.Value, "shiftId", ct);
        var startsOn = request.StartsOn!.Value;
        var people = await SelectAsync(db, request, clock.Today, ct);
        if (people.Any(p => startsOn < p.JoiningDate || (p.EndDate is { } end && startsOn > end)))
        {
            throw new DomainException(AttendanceErrors.OutsideEmployment);
        }

        var ids = people.Select(p => p.Id).ToList();
        var history = await db.Set<ShiftAssignment>()
            .Where(a => ids.Contains(a.EmployeeId))
            .ToListAsync(ct);
        var shiftIds = history.Select(a => a.ShiftId).Distinct().ToList();
        var shiftNames = await db.Set<Shift>()
            .Where(s => shiftIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, s => s.Name, ct);
        var note = request.Note ?? "";

        foreach (var person in people)
        {
            var own = history.Where(a => a.EmployeeId == person.Id).ToList();
            var previous = own.Where(a => a.StartsOn <= startsOn).MaxBy(a => a.StartsOn);
            var sameDay = own.SingleOrDefault(a => a.StartsOn == startsOn);
            ShiftAssignment assignment;
            if (sameDay is null)
            {
                assignment = new ShiftAssignment(person.Id, shift.Id, startsOn, note);
                db.Add(assignment);
            }
            else
            {
                sameDay.Replace(shift.Id, note);
                assignment = sameDay;
            }

            var from = previous is null ? null : shiftNames.GetValueOrDefault(previous.ShiftId);
            Record(activity, notifier, person, assignment, from, shift.Name, note);
        }

        await db.SaveChangesAsync(ct);
        return TypedResults.Ok(new Response(shift.Id, startsOn, ids));
    }

    // SHF-23: the department or company is expanded once, to the people in it now.
    private static async Task<List<Employee>> SelectAsync(
        AppDbContext db,
        Request request,
        DateOnly today,
        CancellationToken ct
    )
    {
        if (
            request.EmployeeIds is not { Count: > 0 }
            && request.DepartmentId is null
            && request.CompanyId is null
        )
        {
            throw new InvalidRequestException(
                "employeeIds",
                "Choose people, a department or a company."
            );
        }

        var people = (
            await db.RequireReferencesAsync<Employee>(request.EmployeeIds ?? [], "employeeIds", ct)
        ).ToList();
        if (request.DepartmentId is { } departmentId)
        {
            await db.RequireReferenceAsync<Department>(departmentId, "departmentId", ct);
            people.AddRange(
                await db.Set<Employee>()
                    .Where(e =>
                        e.DepartmentId == departmentId && (e.EndDate == null || e.EndDate >= today)
                    )
                    .ToListAsync(ct)
            );
        }

        if (request.CompanyId is { } companyId)
        {
            await db.RequireReferenceAsync<Company>(companyId, "companyId", ct);
            people.AddRange(
                await db.Set<Employee>()
                    .Where(e =>
                        e.CompanyId == companyId && (e.EndDate == null || e.EndDate >= today)
                    )
                    .ToListAsync(ct)
            );
        }

        return [.. people.DistinctBy(p => p.Id).OrderBy(p => p.Id)];
    }

    private static void Record(
        IActivityLog activity,
        INotifier notifier,
        Employee person,
        ShiftAssignment assignment,
        string? fromShift,
        string toShift,
        string note
    )
    {
        var startsOn = assignment.StartsOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        activity.Record(
            ActivityAction.ShiftChanged,
            person,
            new ActivityDetails(
                [new FieldChange("shift", fromShift, toShift)],
                $"From {startsOn}" + (note.Length > 0 ? $": {note}" : "")
            )
        );
        notifier.Notify(
            person.Id,
            NotificationKind.ShiftAssigned,
            new NotificationTarget(
                nameof(ShiftAssignment),
                assignment.Id,
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["shift"] = toShift,
                    ["startsOn"] = startsOn,
                }
            )
        );
    }
}
