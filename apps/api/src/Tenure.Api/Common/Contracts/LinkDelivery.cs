namespace Tenure.Api.Common.Contracts;

/// <summary>
/// How an issued link reached the person (04-security.md SEC-22, 08-self-hosting.md HOST-72):
/// <c>email</c> with no link, or <c>link</c> with the link to copy and its expiry.
/// </summary>
public sealed record LinkDelivery(
    LinkDeliveryKind Delivery,
    string? Link,
    DateTimeOffset? ExpiresAt
)
{
    public static LinkDelivery Emailed() => new(LinkDeliveryKind.Email, null, null);
}

public enum LinkDeliveryKind
{
    Email,
    Link,
}

/// <summary>A link whose token row is in the unit of work, waiting to be delivered after commit.</summary>
public sealed record PendingLink(string Link, DateTimeOffset ExpiresAt, EmailMessage Message);
