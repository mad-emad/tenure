namespace Tenure.Api.Features.Identity.Domain;

/// <summary>What a one-time link token is for (03-data-model.md DM-36, 04-security.md SEC-19).</summary>
public enum TokenPurpose
{
    Invitation,
    PasswordReset,
}
