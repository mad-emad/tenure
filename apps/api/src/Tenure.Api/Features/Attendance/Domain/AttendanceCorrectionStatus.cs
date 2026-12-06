namespace Tenure.Api.Features.Attendance.Domain;

/// <summary>The state of an attendance correction; a correction withdrawn while Waiting is deleted (03-data-model.md DM-52).</summary>
public enum AttendanceCorrectionStatus
{
    Waiting,
    Approved,
    Rejected,
}
