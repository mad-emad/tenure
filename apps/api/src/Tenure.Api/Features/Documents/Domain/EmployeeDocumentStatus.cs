namespace Tenure.Api.Features.Documents.Domain;

/// <summary>The state of an employee document, decided once (03-data-model.md DM-99).</summary>
public enum EmployeeDocumentStatus
{
    Waiting,
    Verified,
    Rejected,
}
