namespace Tenure.Api.Common.Contracts;

/// <summary>
/// The working calendar of a person, implemented by Attendance (05-architecture.md ยง3.4): each
/// date's kind from the shift assigned on it and the person's holiday set.
/// </summary>
public interface IWorkCalendar
{
#pragma warning disable CA1716 // the parameter names are fixed by 05-architecture.md ง3.4
    public Task<IReadOnlyList<WorkDay>> GetDaysAsync(
        Guid employeeId,
        DateOnly from,
        DateOnly to,
        CancellationToken ct
    );
#pragma warning restore CA1716
}
