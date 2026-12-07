using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.People;

/// <summary>The People module's part of the sweep type map (04-security.md ISO-18 step 8).</summary>
public sealed class PeopleSweepMap : ISweepMap
{
    public IReadOnlyDictionary<string, Type> Routes { get; } =
        new Dictionary<string, Type>(StringComparer.Ordinal)
        {
            ["/api/v1/employees"] = typeof(Employee),
            ["/api/v1/record-comments"] = typeof(Comment),
        };

    // companyId and departmentId (Organization's ids) and shiftId are declared by Attendance's
    // map, and employeeIds ("Invite selected") by Organization's, so they are not repeated here.
    public IReadOnlyDictionary<string, Type> Members { get; } =
        new Dictionary<string, Type>(StringComparer.Ordinal)
        {
            ["employeeId"] = typeof(Employee),
            ["reportingManagerId"] = typeof(Employee),
        };
}
