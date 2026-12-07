using System.Collections.Concurrent;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Features.Attendance;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Tests.Support;
using static Tenure.Api.Tests.Features.Attendance.AttendanceBuilders;

namespace Tenure.Api.Tests.Features.Attendance;

/// <summary>Runs Attendance's daily task inside one test organization (API-40).</summary>
public static class AttendanceTasks
{
    public static async Task RunDailyAsync(TestOrganization organization, CancellationToken ct)
    {
        await using var scope = organization.Api.Services.CreateAsyncScope();
        using var entered = scope
            .ServiceProvider.GetRequiredService<TenantContext>()
            .Enter(organization.Id);
        var task = scope
            .ServiceProvider.GetServices<IDailyTask>()
            .OfType<AttendanceDailyTask>()
            .Single();
        await task.RunAsync(organization.Id, organization.Today, ct);
    }

    public static async Task<T> WithServiceAsync<T, TService>(
        TestOrganization organization,
        Func<TService, Task<T>> use
    )
        where TService : notnull
    {
        await using var scope = organization.Api.Services.CreateAsyncScope();
        using var entered = scope
            .ServiceProvider.GetRequiredService<TenantContext>()
            .Enter(organization.Id);
        return await use(scope.ServiceProvider.GetRequiredService<TService>());
    }
}

/// <summary>
/// What Attendance gives other modules: the working calendar Leave counts days with
/// (05-architecture.md §3.4), the "Standard" shift of a new organization (SEC-33) and the
/// automatic approval of orphaned corrections (X-47).
/// </summary>
[Trait("Kind", "Integration")]
public sealed class AttendanceContractsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "SEC-33")]
    public async Task A_new_organization_has_the_standard_shift_and_its_first_admin_works_it()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);

        var shift = await org.ReadAsync(db => db.Set<Shift>().SingleAsync(Ct));
        var assignment = await org.ReadAsync(db => db.Set<ShiftAssignment>().SingleAsync(Ct));

        Assert.Equal(
            ("Standard", new TimeOnly(9, 0), new TimeOnly(17, 0), 480, 240, 0),
            (
                shift.Name,
                shift.StartTime,
                shift.EndTime,
                shift.FullDayMinutes,
                shift.HalfDayMinutes,
                shift.ShortfallAllowanceMinutes
            )
        );
        Assert.Equal([1, 2, 3, 4, 5], shift.WorkingDays);
        Assert.Equal(
            (org.Admin.Id, shift.Id, org.Today),
            (assignment.EmployeeId, assignment.ShiftId, assignment.StartsOn)
        );
    }

    [Fact]
    [Trait("Req", "SHF-21")]
    public async Task The_work_calendar_follows_shift_changes_holidays_and_the_weekend()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sundayToThursday = await org.AddShiftAsync(
            "Sun-Thu",
            "08:00",
            "16:00",
            Ct,
            [0, 1, 2, 3, 4]
        );
        var sam = await org.AddStaffAsync(Ct);
        // Friday 5 March onwards: Sunday to Thursday.
        await org.AssignShiftAsync(sam, sundayToThursday, new DateOnly(2027, 3, 5), Ct);
        var holiday = await org.AddHolidayAsync(sundayToThursday, Monday, "Founders' Day", Ct);

        var days = await AttendanceTasks.WithServiceAsync<IReadOnlyList<WorkDay>, IWorkCalendar>(
            org,
            c => c.GetDaysAsync(sam.Id, new DateOnly(2027, 3, 4), Tuesday, Ct)
        );
        var empty = await AttendanceTasks.WithServiceAsync<IReadOnlyList<WorkDay>, IWorkCalendar>(
            org,
            c => c.GetDaysAsync(sam.Id, Tuesday, Monday, Ct)
        );

        Assert.Equal(
            [
                new WorkDay(new DateOnly(2027, 3, 4), WorkDayKind.Working, null),
                new WorkDay(new DateOnly(2027, 3, 5), WorkDayKind.Weekend, null),
                new WorkDay(new DateOnly(2027, 3, 6), WorkDayKind.Weekend, null),
                new WorkDay(new DateOnly(2027, 3, 7), WorkDayKind.Working, null),
                new WorkDay(Monday, WorkDayKind.Holiday, holiday),
                new WorkDay(Tuesday, WorkDayKind.Working, null),
            ],
            days
        );
        Assert.Empty(empty);
    }

    [Fact]
    [Trait("Req", "SHF-21")]
    public async Task The_work_calendar_reads_no_punches_or_leave()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddStaffAsync(Ct);
        await org.AddPunchesAsync(sam, Monday, "09:00-17:00", Ct);
        await using var scope = org.Api.Services.CreateAsyncScope();
        using var entered = scope.ServiceProvider.GetRequiredService<TenantContext>().Enter(org.Id);
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var calendar = scope.ServiceProvider.GetRequiredService<IWorkCalendar>();
        string[] unread =
        [
            db.Model.FindEntityType(typeof(AttendancePunch))!.GetTableName()!,
            db.Model.FindEntityType(typeof(AttendanceDay))!.GetTableName()!,
            db.Model.FindEntityType(typeof(LeaveRequestDay))!.GetTableName()!,
        ];

        using var sql = SqlRecorder.For(db);
        var days = await calendar.GetDaysAsync(sam.Id, Monday, Tuesday, Ct);

        Assert.Equal(2, days.Count);
        Assert.NotEmpty(sql.Commands);
        Assert.DoesNotContain(sql.Commands, command =>
            unread.Any(table => command.Contains($"\"{table}\"", StringComparison.Ordinal))
        );
    }

    [Fact]
    [Trait("Req", "SHF-21")]
    public async Task Dates_before_the_first_shift_are_not_working_days()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct, joiningDate: Joined);
        await org.AssignShiftAsync(sam, await org.StandardShiftIdAsync(), Tuesday, Ct);

        var days = await AttendanceTasks.WithServiceAsync<IReadOnlyList<WorkDay>, IWorkCalendar>(
            org,
            c => c.GetDaysAsync(sam.Id, Monday, Tuesday, Ct)
        );

        Assert.Equal([WorkDayKind.Weekend, WorkDayKind.Working], days.Select(d => d.Kind));
    }
}

/// <summary>
/// The SQL one context sends while it is recorded, read from EF Core's diagnostic events so that
/// a test can prove what a query path does not touch.
/// </summary>
internal sealed class SqlRecorder
    : IObserver<DiagnosticListener>,
        IObserver<KeyValuePair<string, object?>>,
        IDisposable
{
    private readonly DbContext _context;
    private readonly List<IDisposable> _subscriptions = [];
    private readonly ConcurrentQueue<string> _commands = new();

    private SqlRecorder(DbContext context) => _context = context;

    public IReadOnlyCollection<string> Commands => _commands;

    public static SqlRecorder For(DbContext context)
    {
        var recorder = new SqlRecorder(context);
        var all = DiagnosticListener.AllListeners.Subscribe(recorder);
        lock (recorder._subscriptions)
        {
            recorder._subscriptions.Add(all);
        }

        return recorder;
    }

    public void OnNext(DiagnosticListener value)
    {
        if (string.Equals(value.Name, DbLoggerCategory.Name, StringComparison.Ordinal))
        {
            lock (_subscriptions)
            {
                _subscriptions.Add(value.Subscribe(this));
            }
        }
    }

    public void OnNext(KeyValuePair<string, object?> value)
    {
        if (
            string.Equals(
                value.Key,
                RelationalEventId.CommandExecuting.Name,
                StringComparison.Ordinal
            )
            && value.Value is CommandEventData data
            && ReferenceEquals(data.Context, _context)
        )
        {
            _commands.Enqueue(data.Command.CommandText);
        }
    }

    public void OnCompleted() { }

    public void OnError(Exception error) { }

    public void Dispose()
    {
        lock (_subscriptions)
        {
            _subscriptions.ForEach(s => s.Dispose());
            _subscriptions.Clear();
        }
    }
}
