using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Attendance;

/// <summary>The Attendance module's rows of the permission matrix (04-security.md AUTHZ-20).</summary>
public sealed class AttendanceAccessMatrix : IAccessMatrix
{
    private const AccessWords Decider = AccessWords.Manager | AccessWords.Admin;

    public IEnumerable<AccessRow> Rows =>
        [
            // Self-service: no person in the route (ISO-03).
            new("POST", "/api/v1/me/check-ins", AccessWords.Self),
            new("GET", "/api/v1/me/attendance", AccessWords.Self),
            new("GET", "/api/v1/me/attendance/shift", AccessWords.Self),
            new("GET", "/api/v1/me/attendance-corrections", AccessWords.Self),
            new("POST", "/api/v1/me/attendance-corrections", AccessWords.Self),
            // A person's days: self, their manager (read-only, ATT-62) or an Admin.
            new(
                "GET",
                "/api/v1/attendance-days/{employeeId:guid}",
                AccessWords.Self | Decider,
                id => $"/api/v1/attendance-days/{id}"
            ),
            new("GET", "/api/v1/attendance-days", AccessWords.Admin),
            new("PUT", "/api/v1/attendance-days/{employeeId:guid}/{date}", AccessWords.Admin),
            new("POST", "/api/v1/attendance-days/mark-full-day", AccessWords.Admin),
            new("GET", "/api/v1/team/attendance-days", AccessWords.Manager),
            // Corrections: the requester reads and withdraws; the manager or an Admin decides.
            new("GET", "/api/v1/team/attendance-corrections", AccessWords.Manager),
            new("GET", "/api/v1/attendance-corrections", AccessWords.Admin),
            new("GET", "/api/v1/attendance-corrections/{id:guid}", AccessWords.Self | Decider),
            new("POST", "/api/v1/attendance-corrections/{id:guid}/approve", Decider),
            new("POST", "/api/v1/attendance-corrections/{id:guid}/reject", Decider),
            new("POST", "/api/v1/attendance-corrections/{id:guid}/withdraw", AccessWords.Self),
            // Shifts, shift changes and holiday sets are the Admin's (SHF-01, SHF-30).
            new("GET", "/api/v1/shifts", AccessWords.Admin),
            new("GET", "/api/v1/shifts/options", AccessWords.Admin),
            new("GET", "/api/v1/shifts/{id:guid}", AccessWords.Admin),
            new("POST", "/api/v1/shifts", AccessWords.Admin),
            new("PUT", "/api/v1/shifts/{id:guid}", AccessWords.Admin),
            new("DELETE", "/api/v1/shifts/{id:guid}", AccessWords.Admin),
            new("GET", "/api/v1/shift-assignments", AccessWords.Admin),
            new("POST", "/api/v1/shift-assignments", AccessWords.Admin),
            new("DELETE", "/api/v1/shift-assignments/{id:guid}", AccessWords.Admin),
            new("GET", "/api/v1/holiday-sets", AccessWords.Admin),
            new("GET", "/api/v1/holiday-sets/options", AccessWords.Admin),
            new("GET", "/api/v1/holiday-sets/{id:guid}", AccessWords.Admin),
            new("POST", "/api/v1/holiday-sets", AccessWords.Admin),
            new("PUT", "/api/v1/holiday-sets/{id:guid}", AccessWords.Admin),
            new("DELETE", "/api/v1/holiday-sets/{id:guid}", AccessWords.Admin),
        ];
}
