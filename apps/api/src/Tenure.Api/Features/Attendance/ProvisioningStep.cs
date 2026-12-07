using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Attendance;

/// <summary>
/// <see cref="IProvisioningStep"/>: every new Minimal organization gets the shift "Standard" and
/// its first Admin is put on it from their joining date (05-architecture.md §3.4, SHF-24).
/// </summary>
public sealed class ProvisioningStep(AppDbContext db) : IProvisioningStep
{
    public const string StandardShiftName = "Standard";

    public int Order => 100;

    public Task RunAsync(ProvisioningContext context, CancellationToken ct)
    {
        // Monday to Friday 09:00–17:00, 8 h full day, 4 h half day, no allowance: the values of
        // the chapter's worked examples (SHF-03 to SHF-05, SHF-21).
        var shift = new Shift(
            StandardShiftName,
            new TimeOnly(9, 0),
            new TimeOnly(17, 0),
            fullDayMinutes: 480,
            halfDayMinutes: 240,
            Shift.DefaultWorkingDays
        );
        shift.Change(
            StandardShiftName,
            "",
            TagColor.Blue,
            shift.StartTime,
            shift.EndTime,
            shift.FullDayMinutes,
            shift.HalfDayMinutes,
            0,
            Shift.DefaultWorkingDays
        );
        db.Add(shift);
        db.Add(new ShiftAssignment(context.AdminEmployeeId, shift.Id, context.Today, ""));
        return Task.CompletedTask;
    }
}
