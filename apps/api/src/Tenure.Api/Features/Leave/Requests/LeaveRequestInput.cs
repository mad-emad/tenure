using System.ComponentModel.DataAnnotations;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Features.Leave.Domain;

namespace Tenure.Api.Features.Leave.Requests;

public sealed record LeaveRequestInput
{
    public sealed record Portion
    {
        [Required]
        public required DateOnly? Date { get; init; }

        [Required]
        public required DayHalf? Half { get; init; }
    }

    [Required]
    public required Guid? LeavePolicyId { get; init; }

    [Required]
    public required DateOnly? StartDate { get; init; }

    [Required]
    public required DateOnly? EndDate { get; init; }

    [MaxLength(LeaveRules.MaxRangeDays)]
    public IReadOnlyList<Portion>? Portions { get; init; }

    [StringLength(LeaveRequest.ReasonMaxLength)]
    public string? Reason
    {
        get;
        init => field = TextInput.Clean(value);
    }

    public void CheckRange(DateOnly today)
    {
        var start = StartDate!.Value;
        var end = EndDate!.Value;
        if (end < start || end.DayNumber - start.DayNumber + 1 > LeaveRules.MaxRangeDays)
        {
            throw new InvalidRequestException(
                "endDate",
                "Choose an ordered date range of at most 366 days."
            );
        }

        if (!LeaveRules.WithinLeaveYears(start, end, today))
        {
            throw new DomainException(LeaveErrors.OutsideLeaveYears);
        }
    }

    public IReadOnlyDictionary<DateOnly, DayHalf> CheckPortions(PersonLeave context)
    {
        Dictionary<DateOnly, DayHalf> result = [];
        foreach (var portion in Portions ?? [])
        {
            var date = portion.Date!.Value;
            if (
                date < StartDate
                || date > EndDate
                || !context.IsWorkingDay(date)
                || !result.TryAdd(date, portion.Half!.Value)
            )
            {
                throw new InvalidRequestException(
                    "portions",
                    "Choose at most one portion for each working date in the range."
                );
            }
        }

        return result;
    }
}
