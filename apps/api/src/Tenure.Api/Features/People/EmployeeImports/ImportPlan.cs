using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.People.EmployeeImports;

public enum ImportRowAction
{
    Create,
    Update,
    Error,
}

/// <summary>A problem in one cell: the column header and a message for the person (PPL-51).</summary>
public sealed record ImportIssue(string Column, string Message);

/// <summary>
/// The values one row sets. A null field is an empty cell: for a new person the default, for an
/// update "leave unchanged" (PPL-55).
/// </summary>
public sealed class ImportValues
{
    public string? Name { get; set; }
    public string? WorkEmail { get; set; }
    public Guid? CompanyId { get; set; }
    public Guid? DepartmentId { get; set; }
    public string? JobTitle { get; set; }
    public DateOnly? JoiningDate { get; set; }
    public WorkType? WorkType { get; set; }
    public TimeType? TimeType { get; set; }
    public NoticePeriod? NoticePeriod { get; set; }
    public string? WorkLocation { get; set; }
    public Guid? ShiftId { get; set; }
    public string? Phone { get; set; }
    public string? PersonalEmail { get; set; }
    public string? Address { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public Gender? Gender { get; set; }
    public string? Nationality { get; set; }
    public MaritalStatus? MaritalStatus { get; set; }
    public string? EmergencyContactName { get; set; }
    public string? EmergencyContactPhone { get; set; }
    public string? EmergencyContactRelation { get; set; }

    /// <summary>The resolved manager: an existing person's id or a new row's planned id.</summary>
    public Guid? ManagerId { get; set; }
}

/// <summary>What one row will do, or why it cannot.</summary>
public sealed class ImportRowPlan(int number)
{
    public int Number { get; } = number;
    public ImportRowAction Action =>
        Errors.Count > 0 ? ImportRowAction.Error
        : MatchedId is null ? ImportRowAction.Create
        : ImportRowAction.Update;

    /// <summary>The person this row updates, or the id a new person will get.</summary>
    public Guid PersonId { get; set; }
    public Guid? MatchedId { get; set; }

    /// <summary>The number as written in the file (normalized), or null for an allocated one.</summary>
    public string? EmployeeNumber { get; set; }
    public string? ManagerReference { get; set; }
    public ImportValues Values { get; } = new();
    public IList<ImportIssue> Errors { get; } = new List<ImportIssue>();
    public IList<ImportIssue> Warnings { get; } = new List<ImportIssue>();

    public void Error(string column, string message) =>
        Errors.Add(new ImportIssue(column, message));
}

public sealed record ImportPlan(IReadOnlyList<ImportRowPlan> Rows)
{
    public bool HasErrors => Rows.Any(r => r.Errors.Count > 0);
}
