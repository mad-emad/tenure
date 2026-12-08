using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Leave.Domain;

namespace Tenure.Api.Features.Leave.Requests;

public static class PreviewLeaveRequest
{
    public sealed record CountedDay(DateOnly Date, IReadOnlyList<DayHalf> Halves, decimal Cost);

    public sealed record SkippedDay(DateOnly Date, WorkDayKind Kind, string? HolidayName);

    public sealed record Response(
        IReadOnlyList<CountedDay> Days,
        IReadOnlyList<SkippedDay> NotCounted,
        decimal Total,
        decimal? LowestProjectedBalance
    );

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/preview", Handle)
            .WithName(nameof(PreviewLeaveRequest))
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<Response>> Handle(
        LeaveRequestInput input,
        CurrentUser user,
        LeaveRequestChecks checks,
        AppDbContext db,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var preview = await checks.PrepareAsync(input, user.EmployeeId, clock.Today, ct);
        return TypedResults.Ok(await DescribeAsync(db, preview, ct));
    }

    private static async Task<Response> DescribeAsync(
        AppDbContext db,
        LeaveRequestChecks.Prepared preview,
        CancellationToken ct
    )
    {
        var ids = preview
            .Plan.Uncounted.Select(day => day.HolidayId)
            .OfType<Guid>()
            .Distinct()
            .ToList();
        var holidays =
            ids.Count == 0
                ? new Dictionary<Guid, string>()
                : await db.Set<Holiday>()
                    .AsNoTracking()
                    .Where(day => ids.Contains(day.Id))
                    .ToDictionaryAsync(day => day.Id, day => day.Name, ct);
        return new Response(
            [
                .. preview.Plan.Days.Select(day => new CountedDay(
                    day.Date,
                    day.Halves,
                    LeaveRules.Cost(day.Halves.Count, isWorkingDay: true)
                )),
            ],
            [
                .. preview.Plan.Uncounted.Select(day => new SkippedDay(
                    day.Date,
                    day.Kind,
                    day.HolidayId is { } id ? holidays.GetValueOrDefault(id) : null
                )),
            ],
            preview.Plan.Total,
            preview.LowestProjectedBalance
        );
    }
}
