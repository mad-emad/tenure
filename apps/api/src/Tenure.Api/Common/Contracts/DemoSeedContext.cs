namespace Tenure.Api.Common.Contracts;

/// <summary>
/// What every <see cref="IDemoSeed"/> shares: the new demo organization, its local date, the
/// three demo people chosen in advance (DEMO-20), and rows registered by key by earlier seeds.
/// </summary>
public sealed class DemoSeedContext(
    Guid organizationId,
    DateOnly today,
    Guid hrAdminId,
    Guid teamLeadId,
    Guid contributorId
)
{
    private readonly Dictionary<string, Guid> _keys = new(StringComparer.Ordinal);

    public Guid OrganizationId { get; } = organizationId;

    public DateOnly Today { get; } = today;

    public Guid HrAdminId { get; } = hrAdminId;

    public Guid TeamLeadId { get; } = teamLeadId;

    public Guid ContributorId { get; } = contributorId;

    public void Register(string key, Guid id) => _keys.Add(key, id);

    public Guid Get(string key) =>
        _keys.TryGetValue(key, out var id)
            ? id
            : throw new KeyNotFoundException($"No demo row was registered as '{key}'.");
}
