using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Leave;

public sealed class LeaveAccessMatrix : IAccessMatrix
{
    private const AccessWords Decider = AccessWords.Manager | AccessWords.Admin;

    public IEnumerable<AccessRow> Rows =>
        [
            new("GET", "/api/v1/leave-policies", AccessWords.Admin),
            new("GET", "/api/v1/leave-policies/options", AccessWords.Admin),
            new("GET", "/api/v1/leave-policies/{id:guid}", AccessWords.Admin),
            new("POST", "/api/v1/leave-policies", AccessWords.Admin),
            new("PUT", "/api/v1/leave-policies/{id:guid}", AccessWords.Admin),
            new("DELETE", "/api/v1/leave-policies/{id:guid}", AccessWords.Admin),
            new("GET", "/api/v1/me/leave-balances", AccessWords.Self),
            new("GET", "/api/v1/leave-balances/{id:guid}", AccessWords.Self | Decider, id =>
                $"/api/v1/leave-balances/{id}"
            ),
            new("PUT", "/api/v1/leave-balances/{id:guid}/{leavePolicyId:guid}", AccessWords.Admin),
            new("GET", "/api/v1/me/leave-requests", AccessWords.Self),
            new("POST", "/api/v1/me/leave-requests", AccessWords.Self),
            new("POST", "/api/v1/me/leave-requests/preview", AccessWords.Self),
            new("GET", "/api/v1/team/leave-requests", AccessWords.Manager),
            new("GET", "/api/v1/team/leave-calendar", AccessWords.Manager),
            new("GET", "/api/v1/leave-requests", AccessWords.Admin),
            new("GET", "/api/v1/leave-requests/{id:guid}", AccessWords.Self | Decider),
            new("POST", "/api/v1/leave-requests/{id:guid}/approve", Decider),
            new("POST", "/api/v1/leave-requests/{id:guid}/reject", Decider),
            new("POST", "/api/v1/leave-requests/{id:guid}/cancel", AccessWords.Self | Decider),
        ];
}
