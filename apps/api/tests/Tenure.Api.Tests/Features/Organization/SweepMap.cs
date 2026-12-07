using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Organization;

/// <summary>The Organization module's part of the sweep type map (04-security.md ISO-18 step 8).</summary>
public sealed class OrganizationSweepMap : ISweepMap
{
    public IReadOnlyDictionary<string, Type> Routes { get; } =
        new Dictionary<string, Type>(StringComparer.Ordinal)
        {
            ["/api/v1/companies"] = typeof(Company),
            ["/api/v1/departments"] = typeof(Department),
            ["/api/v1/about/milestones"] = typeof(Milestone),
            ["/api/v1/about/board-members"] = typeof(BoardMember),
        };

    public IReadOnlyDictionary<string, Type> Members { get; } =
        new Dictionary<string, Type>(StringComparer.Ordinal)
        {
            ["parentCompanyId"] = typeof(Company),
            // Assign people to a department (ORG-22).
            ["employeeIds"] = typeof(Employee),
        };
}
