namespace Tenure.Api.Features.Organization.Domain;

/// <summary>
/// Who a leave policy or an announcement applies to, evaluated live (03-data-model.md DM-80,
/// DM-130). The named ids are companies, departments or employees.
/// </summary>
public enum AudienceScope
{
    Everyone,
    Company,
    Department,
    Employees,
}
