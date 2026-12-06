using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Praise.Domain;

/// <summary>Recognition from one person to another, visible to everyone (03-data-model.md DM-134).</summary>
public sealed class Praise : ITenantOwned, IAudited
{
    public const int MessageMaxLength = 500;

    private Praise() { } // for EF Core

    public Praise(Guid giverId, Guid recipientId, PraiseBadge badge, string message)
    {
        Id = Guid.CreateVersion7();
        GiverId = giverId;
        RecipientId = recipientId;
        Badge = badge;
        Message = message;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public Guid GiverId { get; private set; }
    public Guid RecipientId { get; private set; }
    public PraiseBadge Badge { get; private set; }
    public string Message { get; private set; } = "";

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }
}
