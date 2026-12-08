using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Leave;

public sealed class LeaveSweepMap : ISweepMap
{
    public IReadOnlyDictionary<string, Type> Routes { get; } =
        new Dictionary<string, Type>(StringComparer.Ordinal)
        {
            ["/api/v1/leave-policies"] = typeof(LeavePolicy),
            ["/api/v1/leave-balances"] = typeof(Employee),
            ["/api/v1/leave-balances/{id}"] = typeof(LeavePolicy),
            ["/api/v1/leave-requests"] = typeof(LeaveRequest),
        };

    public IReadOnlyDictionary<string, Type> Members { get; } =
        new Dictionary<string, Type>(StringComparer.Ordinal)
        {
            ["leavePolicyId"] = typeof(LeavePolicy),
            ["audienceIds"] = typeof(Company),
        };
}
