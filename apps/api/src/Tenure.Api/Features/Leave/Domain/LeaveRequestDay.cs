using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Leave.Domain;

/// <summary>
/// Half a day a leave request covers, worth 0.5 day; a full day is two rows
/// (03-data-model.md DM-83). <see cref="IsActive"/> is true exactly while the request is Waiting
/// or Approved (DM-154).
/// </summary>
public sealed class LeaveRequestDay : ITenantOwned, IAudited
{
    private LeaveRequestDay() { } // for EF Core

    public LeaveRequestDay(LeaveRequest request, DateOnly date, DayHalf half)
    {
        Id = Guid.CreateVersion7();
        LeaveRequestId = request.Id;
        EmployeeId = request.EmployeeId;
        Date = date;
        Half = half;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public Guid LeaveRequestId { get; private set; }

    /// <summary>The request's requester, copied for the unique index of DM-85.</summary>
    public Guid EmployeeId { get; private set; }

    public DateOnly Date { get; private set; }
    public DayHalf Half { get; private set; }
    public bool IsActive { get; private set; } = true;

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    /// <summary>The day stops being live when its request leaves Waiting and Approved (DM-154).</summary>
    public void Release() => IsActive = false;
}
