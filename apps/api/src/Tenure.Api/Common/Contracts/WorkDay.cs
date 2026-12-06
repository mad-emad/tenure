namespace Tenure.Api.Common.Contracts;

/// <summary>One date of <see cref="IWorkCalendar"/>.</summary>
public sealed record WorkDay(DateOnly Date, WorkDayKind Kind, Guid? HolidayId);
