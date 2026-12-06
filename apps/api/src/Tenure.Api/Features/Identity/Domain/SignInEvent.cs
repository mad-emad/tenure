using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Identity.Domain;

/// <summary>One successful sign-in, demo entry or demo person switch (03-data-model.md DM-37). Append-only.</summary>
public sealed class SignInEvent : ITenantOwned
{
    private SignInEvent() { } // for EF Core

    public SignInEvent(Guid accountId, DateTimeOffset occurredAt)
    {
        Id = Guid.CreateVersion7();
        AccountId = accountId;
        OccurredAt = occurredAt;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public Guid AccountId { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }
}
