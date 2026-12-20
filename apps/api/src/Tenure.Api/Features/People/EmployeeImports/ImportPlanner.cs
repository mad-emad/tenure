using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Export;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;
using C = Tenure.Api.Features.People.EmployeeImports.ImportColumns;

namespace Tenure.Api.Features.People.EmployeeImports;

/// <summary>
/// Validates every row of an import against the organization's data and against the other rows
/// (PPL-51 to PPL-55) and plans what each row does. It saves nothing; the preview returns the plan
/// and the commit applies it when no row has an error.
/// </summary>
public sealed class ImportPlanner(AppDbContext db, PeopleGuards guards, OrgClock clock)
{
    private static readonly EmailAddressAttribute Email = new();

    public async Task<ImportPlan> PlanAsync(
        IReadOnlyList<ImportSheetRow> rows,
        CancellationToken ct
    )
    {
        var data = await ImportData.LoadAsync(db, guards, ct);
        var plans = rows.Select(row => ParseRow(row, data)).ToList();
        CheckDuplicates(plans, data);
        ResolveManagers(plans, data);
        await CheckJoiningDatesAsync(plans, data, ct);
        return new ImportPlan(plans);
    }

    private ImportRowPlan ParseRow(ImportSheetRow row, ImportData data)
    {
        var plan = new ImportRowPlan(row.Number);
        ParseNumber(row, plan, data);
        plan.PersonId = plan.MatchedId ?? Guid.CreateVersion7();
        var isNew = plan.MatchedId is null;
        ParseFields(row, plan, data, isNew);
        CheckDates(plan);
        if (isNew)
        {
            CheckRequired(row, plan);
        }
        else if (data.IsDemoPerson(plan.PersonId) && plan.Values.WorkEmail is { } email)
        {
            if (
                !string.Equals(
                    Account.Normalize(email),
                    data.ById[plan.PersonId].Email,
                    StringComparison.Ordinal
                )
            )
            {
                plan.Error(C.WorkEmail, "Not available for the demo people.");
            }
        }

        return plan;
    }

    private void ParseNumber(ImportSheetRow row, ImportRowPlan plan, ImportData data)
    {
        var number = row[C.EmployeeNumber].Text;
        if (number.Length > 0)
        {
            plan.EmployeeNumber = PeopleRules.NormalizeNumber(number);
            if (data.ByNumber.TryGetValue(plan.EmployeeNumber, out var match))
            {
                plan.MatchedId = match.Id;
                if (match.EndDate is { } end && end < clock.Today)
                {
                    plan.Error(
                        C.EmployeeNumber,
                        "Reactivate this person before updating them by import."
                    );
                }
            }
            else if (!PeopleRules.IsImportableNumber(plan.EmployeeNumber))
            {
                plan.Error(C.EmployeeNumber, "Use 1 to 20 characters: letters, digits, - or _.");
            }
        }
    }

    private static void ParseFields(
        ImportSheetRow row,
        ImportRowPlan plan,
        ImportData data,
        bool isNew
    )
    {
        var v = plan.Values;
        v.Name = Text(row, plan, C.FullName, Employee.NameMaxLength);
        v.WorkEmail = EmailText(row, plan, C.WorkEmail, Account.EmailMaxLength);
        v.CompanyId = Lookup(row, plan, C.Company, data.Companies, "company");
        v.DepartmentId = Lookup(row, plan, C.Department, data.Departments, "department");
        v.JobTitle = Text(row, plan, C.JobTitle, Employee.JobTitleMaxLength);
        plan.ManagerReference = Text(row, plan, C.ReportingManager, Account.EmailMaxLength);
        v.JoiningDate = DateCell(row, plan, C.JoiningDate);
        v.WorkType = EnumCell<WorkType>(row, plan, C.WorkType);
        v.TimeType = EnumCell<TimeType>(row, plan, C.TimeType);
        v.NoticePeriod = EnumCell<NoticePeriod>(row, plan, C.NoticePeriod);
        v.WorkLocation = Text(row, plan, C.WorkLocation, Employee.WorkLocationMaxLength);
        ParseShift(row, plan, data, isNew);
        v.Phone = PhoneText(row, plan, C.Phone);
        v.PersonalEmail = EmailText(row, plan, C.PersonalEmail, PeopleRules.PersonalEmailMaxLength);
        v.Address = Text(row, plan, C.Address, Employee.AddressMaxLength);
        v.DateOfBirth = DateCell(row, plan, C.DateOfBirth);
        v.Gender = EnumCell<Gender>(row, plan, C.Gender);
        v.Nationality = Text(row, plan, C.Nationality, Employee.NationalityMaxLength);
        v.MaritalStatus = EnumCell<MaritalStatus>(row, plan, C.MaritalStatus);
        v.EmergencyContactName = Text(
            row,
            plan,
            C.EmergencyContactName,
            Employee.EmergencyContactNameMaxLength
        );
        v.EmergencyContactPhone = PhoneText(row, plan, C.EmergencyContactPhone);
        v.EmergencyContactRelation = Text(
            row,
            plan,
            C.EmergencyContactRelation,
            Employee.EmergencyContactRelationMaxLength
        );
    }

    private static void ParseShift(
        ImportSheetRow row,
        ImportRowPlan plan,
        ImportData data,
        bool isNew
    )
    {
        if (isNew)
        {
            plan.Values.ShiftId = Lookup(row, plan, C.Shift, data.Shifts, "shift");
        }
        else if (!row[C.Shift].IsEmpty)
        {
            plan.Warnings.Add(
                new ImportIssue(C.Shift, "Ignored for an existing person: change shifts in Shifts.")
            );
        }
    }

    private void CheckDates(ImportRowPlan plan)
    {
        var today = clock.Today;
        if (plan.Values.JoiningDate > today.AddDays(PeopleRules.MaxDaysAhead))
        {
            plan.Error(C.JoiningDate, "The joining date can be at most 365 days from today.");
        }

        if (!PeopleRules.IsValidDateOfBirth(plan.Values.DateOfBirth, today))
        {
            plan.Error(C.DateOfBirth, "The date of birth must be between 1900-01-01 and today.");
        }
    }

    private static void CheckRequired(ImportSheetRow row, ImportRowPlan plan)
    {
        foreach (var column in C.RequiredForNew)
        {
            if (row[column].IsEmpty)
            {
                plan.Error(column, "Required for a new person.");
            }
        }
    }

    // PPL-54: the same number or work email on two rows is an error on both; a work email of
    // another person of the organization is in use.
    private static void CheckDuplicates(List<ImportRowPlan> plans, ImportData data)
    {
        foreach (
            var group in plans
                .Where(p => p.EmployeeNumber is not null)
                .GroupBy(p => p.EmployeeNumber, StringComparer.Ordinal)
                .Where(g => g.Count() > 1)
        )
        {
            foreach (var plan in group)
            {
                plan.Error(C.EmployeeNumber, "This employee number is on more than one row.");
            }
        }

        foreach (
            var group in plans
                .Where(p => p.Values.WorkEmail is not null)
                .GroupBy(p => Account.Normalize(p.Values.WorkEmail!), StringComparer.Ordinal)
        )
        {
            if (group.Count() > 1)
            {
                foreach (var plan in group)
                {
                    plan.Error(C.WorkEmail, "This email is on more than one row.");
                }
            }
            else if (
                data.ByEmail.TryGetValue(group.Key, out var owner)
                && owner.Id != group.First().PersonId
            )
            {
                group.First().Error(C.WorkEmail, "This email is already in use");
            }
        }
    }

    // PPL-52, PPL-54: a reporting manager is an employee number or a work email of an existing
    // person or of another row; never the person, never an ended person, never a loop (ORG-31).
    private void ResolveManagers(List<ImportRowPlan> plans, ImportData data)
    {
        var fileByKey = FileKeys(plans, data);
        var managers = data.ById.ToDictionary(p => p.Key, p => p.Value.ManagerId);
        foreach (var plan in plans)
        {
            if (plan.ManagerReference is not { } reference)
            {
                continue;
            }

            var manager = Resolve(reference, fileByKey, data);
            if (manager is null)
            {
                plan.Error(C.ReportingManager, "No person has this employee number or work email.");
            }
            else if (manager == plan.PersonId)
            {
                plan.Error(C.ReportingManager, "A person cannot report to themselves.");
            }
            else if (
                data.ById.TryGetValue(manager.Value, out var existing)
                && existing.EndDate is { } end
                && end < clock.Today
            )
            {
                plan.Error(C.ReportingManager, "This person's employment has ended.");
            }
            else if (
                plan.MatchedId is { } matched
                && data.IsDemoPerson(matched)
                && data.ById[matched].ManagerId != manager
            )
            {
                plan.Error(C.ReportingManager, "Not available for the demo people.");
            }
            else
            {
                plan.Values.ManagerId = manager;
                managers[plan.PersonId] = manager;
            }
        }

        foreach (var plan in plans.Where(p => p.Values.ManagerId is not null))
        {
            if (Hierarchy.WouldCycle(plan.PersonId, plan.Values.ManagerId, managers))
            {
                plan.Error(C.ReportingManager, "This reporting line would form a loop.");
            }
        }
    }

    private static Dictionary<string, Guid> FileKeys(List<ImportRowPlan> plans, ImportData data)
    {
        var fileByKey = new Dictionary<string, Guid>(StringComparer.Ordinal);
        foreach (var plan in plans)
        {
            if (plan.EmployeeNumber is { } number)
            {
                fileByKey.TryAdd(number, plan.PersonId);
            }

            var email = plan.Values.WorkEmail
                ?? (plan.MatchedId is { } id ? data.ById[id].Email : null);
            if (email is not null)
            {
                fileByKey.TryAdd(Account.Normalize(email), plan.PersonId);
            }
        }

        return fileByKey;
    }

    private static Guid? Resolve(
        string reference,
        Dictionary<string, Guid> fileByKey,
        ImportData data
    )
    {
        var number = PeopleRules.NormalizeNumber(reference);
        var email = Account.Normalize(reference);
        if (fileByKey.TryGetValue(number, out var byNumber))
        {
            return byNumber;
        }

        if (fileByKey.TryGetValue(email, out var byEmail))
        {
            return byEmail;
        }

        return data.ByNumber.TryGetValue(number, out var n) ? n.Id
            : data.ByEmail.TryGetValue(email, out var e) ? e.Id
            : null;
    }

    // PPL-06 applies to an import that moves a joining date too.
    private async Task CheckJoiningDatesAsync(
        List<ImportRowPlan> plans,
        ImportData data,
        CancellationToken ct
    )
    {
        foreach (
            var plan in plans.Where(p =>
                p.MatchedId is not null && p.Values.JoiningDate is not null
            )
        )
        {
            var joining = plan.Values.JoiningDate!.Value;
            var person = data.ById[plan.PersonId];
            if (joining == person.JoiningDate)
            {
                continue;
            }

            if (
                await guards.JoiningDateProblemAsync(plan.PersonId, joining, person.EndDate, ct) is
                { } problem
            )
            {
                plan.Error(C.JoiningDate, problem);
            }
            else if (await guards.HasRecordsBeforeAsync(plan.PersonId, joining, ct))
            {
                plan.Error(
                    C.JoiningDate,
                    "This person has records dated before this joining date."
                );
            }
        }
    }

    private static string? Text(ImportSheetRow row, ImportRowPlan plan, string column, int max)
    {
        var text = row[column].Text;
        if (text.Length == 0)
        {
            return null;
        }

        if (text.Length > max)
        {
            plan.Error(
                column,
                $"Use at most {max.ToString(CultureInfo.InvariantCulture)} characters."
            );
        }

        return text;
    }

    private static string? EmailText(ImportSheetRow row, ImportRowPlan plan, string column, int max)
    {
        var text = Text(row, plan, column, max);
        if (text is not null && !Email.IsValid(text))
        {
            plan.Error(column, "Enter a valid email address.");
        }

        return text;
    }

    private static string? PhoneText(ImportSheetRow row, ImportRowPlan plan, string column)
    {
        var text = Text(row, plan, column, Employee.PhoneMaxLength);
        if (
            text is not null
            && !Regex.IsMatch(
                text,
                PeopleRules.PhonePattern,
                RegexOptions.None,
                TimeSpan.FromSeconds(1)
            )
        )
        {
            plan.Error(column, "Use digits, spaces and + - ( ) only.");
        }

        return text;
    }

    private static Guid? Lookup(
        ImportSheetRow row,
        ImportRowPlan plan,
        string column,
        IReadOnlyDictionary<string, Guid> names,
        string noun
    )
    {
        var text = row[column].Text;
        if (text.Length == 0)
        {
            return null;
        }

        if (names.TryGetValue(text, out var id))
        {
            return id;
        }

        plan.Error(column, $"No {noun} is named \"{text}\".");
        return null;
    }

    private static DateOnly? DateCell(ImportSheetRow row, ImportRowPlan plan, string column)
    {
        var cell = row[column];
        if (cell.IsEmpty)
        {
            return null;
        }

        if (cell.Date is { } date)
        {
            return date;
        }

        if (
            DateOnly.TryParseExact(
                cell.Text,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsed
            )
        )
        {
            return parsed;
        }

        plan.Error(column, "Enter a date as YYYY-MM-DD.");
        return null;
    }

    private static T? EnumCell<T>(ImportSheetRow row, ImportRowPlan plan, string column)
        where T : struct, Enum
    {
        var text = row[column].Text;
        if (text.Length == 0)
        {
            return null;
        }

        if (PeopleRules.TryParseLabel<T>(text, out var value))
        {
            return value;
        }

        plan.Error(
            column,
            $"Use one of: {string.Join(", ", Enum.GetValues<T>().Select(e => Exporter.EnumLabel(e)))}."
        );
        return null;
    }
}

/// <summary>The organization's data an import is checked against, read once.</summary>
public sealed class ImportData
{
    public required IReadOnlyDictionary<string, Guid> Companies { get; init; }
    public required IReadOnlyDictionary<string, Guid> Departments { get; init; }
    public required IReadOnlyDictionary<string, Guid> Shifts { get; init; }
    public required IReadOnlyDictionary<Guid, ImportPerson> ById { get; init; }
    public required IReadOnlyDictionary<string, ImportPerson> ByNumber { get; init; }
    public required IReadOnlyDictionary<string, ImportPerson> ByEmail { get; init; }
    public required IReadOnlySet<Guid> DemoPeople { get; init; }

    public bool IsDemoPerson(Guid id) => DemoPeople.Contains(id);

    public static async Task<ImportData> LoadAsync(
        AppDbContext db,
        PeopleGuards guards,
        CancellationToken ct
    )
    {
        var people = await (
            from e in db.Set<Employee>()
            join a in db.Set<Account>() on e.Id equals a.Id
            select new ImportPerson(
                e.Id,
                e.EmployeeNumber,
                a.NormalizedEmail ?? "",
                e.EndDate,
                e.ReportingManagerId,
                e.JoiningDate
            )
        )
            .AsNoTracking()
            .ToListAsync(ct);
        var organization = await guards.OrganizationAsync(ct);
        HashSet<Guid> demo = organization.IsDemo
            ?
            [
                .. new[]
                {
                    organization.DemoAdminId,
                    organization.DemoTeamLeadId,
                    organization.DemoContributorId,
                }.OfType<Guid>(),
            ]
            : [];
        return new ImportData
        {
            Companies = await NamesAsync(
                db.Set<Company>().Select(c => new { c.Name, c.Id }).ToListAsync(ct),
                x => x.Name,
                x => x.Id
            ),
            Departments = await NamesAsync(
                db.Set<Department>().Select(d => new { d.Name, d.Id }).ToListAsync(ct),
                x => x.Name,
                x => x.Id
            ),
            Shifts = await NamesAsync(
                db.Set<Shift>().Select(s => new { s.Name, s.Id }).ToListAsync(ct),
                x => x.Name,
                x => x.Id
            ),
            ById = people.ToDictionary(p => p.Id),
            ByNumber = people
                .GroupBy(p => PeopleRules.NormalizeNumber(p.EmployeeNumber), StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal),
            ByEmail = people
                .Where(p => p.Email.Length > 0)
                .ToDictionary(p => p.Email, StringComparer.Ordinal),
            DemoPeople = demo,
        };
    }

    // Names compare like their unique index: case-insensitive after trimming (X-82).
    private static async Task<IReadOnlyDictionary<string, Guid>> NamesAsync<T>(
        Task<List<T>> rows,
        Func<T, string> name,
        Func<T, Guid> id
    )
    {
        var result = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in await rows)
        {
            result.TryAdd(name(row).Trim(), id(row));
        }

        return result;
    }
}

/// <summary>One existing person as the import sees them; <see cref="Email"/> is normalized.</summary>
public sealed record ImportPerson(
    Guid Id,
    string EmployeeNumber,
    string Email,
    DateOnly? EndDate,
    Guid? ManagerId,
    DateOnly JoiningDate
);
