using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Exits.Domain;

/// <summary>
/// A resignation filed by the person or a termination filed by an Admin. On approval the last
/// working date becomes the employee's end date (03-data-model.md DM-123).
/// </summary>
public sealed class ExitRequest : ITenantOwned, IAudited, IHasStatus
{
    public const int ReasonMaxLength = 2000;
    public const int DecisionNoteMaxLength = 2000;

    private ExitRequest() { } // for EF Core

    public ExitRequest(
        Guid employeeId,
        Guid filedById,
        ExitKind kind,
        DateOnly lastWorkingDate,
        string reason,
        bool discussedWithEmployee
    )
    {
        Id = Guid.CreateVersion7();
        EmployeeId = employeeId;
        FiledById = filedById;
        Kind = kind;
        LastWorkingDate = lastWorkingDate;
        Reason = reason;
        DiscussedWithEmployee = discussedWithEmployee;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor

    /// <summary>The person leaving.</summary>
    public Guid EmployeeId { get; private set; }

    /// <summary>The leaver for a resignation, an Admin for a termination; only they edit or withdraw it.</summary>
    public Guid FiledById { get; private set; }

    public ExitKind Kind { get; private set; }
    public DateOnly LastWorkingDate { get; private set; }
    public string Reason { get; private set; } = "";

    /// <summary>For a termination: whether it was discussed with the person first.</summary>
    public bool DiscussedWithEmployee { get; private set; }

    public ExitRequestStatus Status { get; private set; } = ExitRequestStatus.Waiting;

    /// <summary>Null with <see cref="DecidedAt"/> set means approved automatically (X-47).</summary>
    public Guid? DecidedBy { get; private set; }

    public DateTimeOffset? DecidedAt { get; private set; }
    public string DecisionNote { get; private set; } = "";

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }
}
