using Tenure.Api.Common.Contracts;
using Tenure.Api.Features.Leave.Domain;

namespace Tenure.Api.Features.Leave;

internal enum DemoPolicy
{
    Annual,
    Sick,
    Unpaid,
}

internal sealed record DemoLeave(
    int Number,
    int Employee,
    DemoPolicy Policy,
    int First,
    int Last,
    int Submitted,
    int? Decided,
    int? Decider,
    LeaveRequestStatus Status = LeaveRequestStatus.Approved,
    DayHalf? Half = null,
    string Reason = "",
    string Note = ""
);

internal static class LeaveDemoStory
{
    public static IReadOnlyList<DemoLeave> Named { get; } =
    [
        new(
            1,
            15,
            DemoPolicy.Annual,
            6,
            7,
            -1,
            null,
            null,
            LeaveRequestStatus.Waiting,
            Reason: "Family visit"
        ),
        new(2, 23, DemoPolicy.Annual, 9, 11, -2, null, null, LeaveRequestStatus.Waiting),
        new(
            3,
            41,
            DemoPolicy.Annual,
            3,
            3,
            -1,
            null,
            null,
            LeaveRequestStatus.Waiting,
            DayHalf.Afternoon
        ),
        new(4, 22, DemoPolicy.Annual, 10, 12, -7, -5, 19),
        new(5, 27, DemoPolicy.Annual, -1, 2, -14, -12, 25),
        new(6, 51, DemoPolicy.Sick, 0, 0, 0, 0, 50),
        new(7, 15, DemoPolicy.Annual, 18, 20, -12, -10, 14, Reason: "Trip next month"),
        new(8, 15, DemoPolicy.Annual, -8, -8, -13, -11, 14, Half: DayHalf.Afternoon),
        new(9, 15, DemoPolicy.Sick, -27, -27, -27, -27, 14),
        new(10, 14, DemoPolicy.Annual, 25, 29, -8, -6, 13),
        new(11, 14, DemoPolicy.Annual, -33, -32, -40, -38, 13),
        new(12, 2, DemoPolicy.Annual, 14, 15, -10, -9, 1),
        new(13, 2, DemoPolicy.Sick, -19, -19, -19, -19, 1),
        new(14, 16, DemoPolicy.Annual, -16, -14, -22, -21, 14),
        new(15, 17, DemoPolicy.Unpaid, -22, -22, -26, -25, 14),
        new(
            16,
            18,
            DemoPolicy.Annual,
            4,
            4,
            -4,
            -3,
            14,
            LeaveRequestStatus.Rejected,
            Note: "Release week. Can we move this to the week after?"
        ),
        new(17, 56, DemoPolicy.Unpaid, 8, 12, -6, -4, 50),
        new(18, 48, DemoPolicy.Annual, -40, -38, -46, -45, 48, LeaveRequestStatus.Cancelled),
    ];

    public static IReadOnlyList<int> FurtherPeople { get; } =
    [4, 7, 8, 9, 10, 13, 19, 25, 26, 30, 31, 32, 33, 36, 39, 40, 44, 45, 46, 49, 50, 53];

    // SEED-22 exceptions that can overlap a further request (only its roster people).
    public static IReadOnlyDictionary<int, int> AttendanceExceptions { get; } =
        new Dictionary<int, int>
        {
            [9] = -4,
            [10] = -13,
            [26] = -6,
            [30] = -3,
            [33] = -2,
            [36] = -1,
            [44] = -2,
            [46] = -17,
            [53] = -8,
        };

    public static DateOnly On(DemoCalendar calendar, int offset) =>
        offset switch
        {
            < 0 => calendar.Before(-offset),
            > 0 => calendar.After(offset),
            _ => calendar.OnOrBefore(calendar.Today),
        };

    public static IReadOnlyList<DateOnly> WorkingDays(
        DemoCalendar calendar,
        DateOnly start,
        DateOnly end
    ) =>
        [
            .. Enumerable
                .Range(0, end.DayNumber - start.DayNumber + 1)
                .Select(start.AddDays)
                .Where(calendar.IsWorkingDay),
        ];
}
