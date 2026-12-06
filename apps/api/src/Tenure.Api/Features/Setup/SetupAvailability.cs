using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Tenure.Api.Common.Configuration;
using Tenure.Api.Common.Persistence;
using OrganizationRow = Tenure.Api.Features.Organization.Domain.Organization;

namespace Tenure.Api.Features.Setup;

/// <summary>
/// Whether first-run setup exists (04-security.md SEC-31): only while the demo is disabled and no
/// non-demo organization exists. Organizations are not tenant-owned, so this reads every row.
/// </summary>
public sealed class SetupAvailability(AppDbContext db, IOptions<DemoOptions> demo)
{
    public async Task<bool> IsOpenAsync(CancellationToken ct) =>
        !demo.Value.Enabled && !await AnyRealOrganizationAsync(db, ct);

    internal static Task<bool> AnyRealOrganizationAsync(AppDbContext db, CancellationToken ct) =>
        db.Set<OrganizationRow>().AnyAsync(o => !o.IsDemo, ct);
}
