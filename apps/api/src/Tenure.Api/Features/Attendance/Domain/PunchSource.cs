namespace Tenure.Api.Features.Attendance.Domain;

/// <summary>Who or what recorded a punch (03-data-model.md DM-51).</summary>
public enum PunchSource
{
    Self,
    Admin,
    FullDay,
    Correction,
}
