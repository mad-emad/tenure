namespace Tenure.Api.Common.Contracts;

/// <summary>
/// Rows every new <see cref="OrganizationProfile.Minimal"/> organization gets from a module (at
/// launch Attendance's default shift). Runs inside the factory's transaction and only adds rows.
/// </summary>
public interface IProvisioningStep
{
    public int Order { get; }

    public Task RunAsync(ProvisioningContext context, CancellationToken ct);
}
