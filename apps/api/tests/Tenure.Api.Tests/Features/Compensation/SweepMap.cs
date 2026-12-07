using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Compensation;

/// <summary>The Compensation module's part of the sweep type map (04-security.md ISO-18 step 8).</summary>
public sealed class CompensationSweepMap : ISweepMap
{
    public IReadOnlyDictionary<string, Type> Routes { get; } =
        new Dictionary<string, Type>(StringComparer.Ordinal)
        {
            ["/api/v1/salary-components"] = typeof(SalaryComponent),
            ["/api/v1/pay-structures"] = typeof(Employee),
            ["/api/v1/pay-structures/{employeeId}/components"] = typeof(PayStructureComponent),
            ["/api/v1/loan-types"] = typeof(LoanType),
            ["/api/v1/loans"] = typeof(Loan),
        };

    public IReadOnlyDictionary<string, Type> Members { get; } =
        new Dictionary<string, Type>(StringComparer.Ordinal)
        {
            ["salaryComponentId"] = typeof(SalaryComponent),
            ["loanTypeId"] = typeof(LoanType),
        };
}
