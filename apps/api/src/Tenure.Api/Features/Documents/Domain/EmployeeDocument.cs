using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Documents.Domain;

/// <summary>One document a person holds; its file is a stored file (03-data-model.md DM-99).</summary>
public sealed class EmployeeDocument : ITenantOwned, IAudited, IHasStatus
{
    public const int RejectionReasonMaxLength = 500;

    private EmployeeDocument() { } // for EF Core

    public EmployeeDocument(Guid employeeId, Guid documentTypeId, DateOnly? expiresOn)
    {
        Id = Guid.CreateVersion7();
        EmployeeId = employeeId;
        DocumentTypeId = documentTypeId;
        ExpiresOn = expiresOn;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public Guid EmployeeId { get; private set; }
    public Guid DocumentTypeId { get; private set; }
    public EmployeeDocumentStatus Status { get; private set; } = EmployeeDocumentStatus.Waiting;

    /// <summary>Set exactly when the type has an expiry (application rule, DM-159).</summary>
    public DateOnly? ExpiresOn { get; private set; }

    /// <summary>Null with <see cref="DecidedAt"/> set means verified without a decider (X-47).</summary>
    public Guid? DecidedBy { get; private set; }

    public DateTimeOffset? DecidedAt { get; private set; }
    public string? RejectionReason { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    /// <summary>Marks a new document verified without a human decider (DOC-12, X-47).</summary>
    public void VerifyAutomatically(DateTimeOffset verifiedAt)
    {
        EnsureWaiting();
        Status = EmployeeDocumentStatus.Verified;
        DecidedBy = null;
        DecidedAt = verifiedAt;
        RejectionReason = null;
    }

    /// <summary>Waiting -> Verified by an Admin other than the owner (DOC-20, DOC-21, AUTHZ-10).</summary>
    public void Verify(Guid deciderId, DateTimeOffset decidedAt)
    {
        EnsureOtherDecider(deciderId);
        EnsureWaiting();
        Status = EmployeeDocumentStatus.Verified;
        DecidedBy = deciderId;
        DecidedAt = decidedAt;
        RejectionReason = null;
    }

    /// <summary>Waiting -> Rejected by an Admin other than the owner (DOC-20, DOC-22, AUTHZ-10).</summary>
    public void Reject(Guid deciderId, DateTimeOffset decidedAt, string reason)
    {
        EnsureOtherDecider(deciderId);
        EnsureWaiting();
        Status = EmployeeDocumentStatus.Rejected;
        DecidedBy = deciderId;
        DecidedAt = decidedAt;
        RejectionReason = reason;
    }

    private void EnsureOtherDecider(Guid deciderId)
    {
        if (deciderId == EmployeeId)
        {
            throw new DomainException(AccessErrors.DocumentsOwnRequest);
        }
    }

    private void EnsureWaiting()
    {
        if (Status != EmployeeDocumentStatus.Waiting)
        {
            throw DomainException.StateChanged(Status);
        }
    }
}
