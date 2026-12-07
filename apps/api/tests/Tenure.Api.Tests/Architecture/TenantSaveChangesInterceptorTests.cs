using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// The save interceptor stamps the entered organization on new rows and refuses any save that
/// would write another organization's data, or any save with none entered (04-security.md ISO-08,
/// 05-architecture.md §3.6 item 4); audit events are append-only (SEC-80).
/// </summary>
[Trait("Kind", "Integration")]
public sealed class TenantSaveChangesInterceptorTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "ISO-08")]
    public async Task A_new_row_gets_the_entered_organization()
    {
        var organization = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var department = new Department($"Stamped {Guid.NewGuid():N}", null);

        await organization.WriteAsync((_, db) => Task.FromResult(db.Add(department)), Ct);

        Assert.Equal(
            organization.Id,
            await organization.ReadAsync(db =>
                db.Set<Department>()
                    .Where(d => d.Id == department.Id)
                    .Select(d => d.OrganizationId)
                    .SingleAsync(Ct)
            )
        );
    }

    [Fact]
    [Trait("Req", "ISO-08")]
    public async Task A_new_row_for_another_organization_is_refused()
    {
        var organization = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var department = new Department($"Foreign {Guid.NewGuid():N}", null);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            organization.WriteAsync(
                (_, db) =>
                {
                    db.Add(department);
                    db.Entry(department).Property(d => d.OrganizationId).CurrentValue =
                        Guid.NewGuid();
                    return Task.CompletedTask;
                },
                Ct
            )
        );
    }

    [Fact]
    [Trait("Req", "ISO-08")]
    public async Task Moving_a_row_to_another_organization_is_refused()
    {
        var organization = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var department = new Department($"Moved {Guid.NewGuid():N}", null);
        await organization.WriteAsync((_, db) => Task.FromResult(db.Add(department)), Ct);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            organization.WriteAsync(
                async (_, db) =>
                {
                    var row = await db.Set<Department>()
                        .SingleAsync(d => d.Id == department.Id, Ct);
                    db.Entry(row).Property(d => d.OrganizationId).CurrentValue = Guid.NewGuid();
                },
                Ct
            )
        );
    }

    [Fact]
    [Trait("Req", "ISO-08")]
    public async Task A_save_with_no_organization_entered_is_refused()
    {
        var api = await host.ApiAsync();
        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Add(new Department($"Orphan {Guid.NewGuid():N}", null));

        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync(Ct));
    }

    [Fact]
    [Trait("Req", "SEC-80")]
    public async Task An_audit_event_cannot_be_changed_or_deleted()
    {
        var organization = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var audit = new AuditEvent(
            organization.Api.Clock.GetUtcNow(),
            organization.Admin.Id,
            "Ada Admin",
            "department.created",
            "department",
            Guid.NewGuid(),
            "Label",
            changes: null,
            note: ""
        );
        await organization.WriteAsync((_, db) => Task.FromResult(db.Add(audit)), Ct);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            organization.WriteAsync(
                async (_, db) =>
                {
                    var row = await db.Set<AuditEvent>().SingleAsync(e => e.Id == audit.Id, Ct);
                    db.Entry(row).Property(e => e.Note).CurrentValue = "changed";
                },
                Ct
            )
        );
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            organization.WriteAsync(
                async (_, db) =>
                    db.Remove(await db.Set<AuditEvent>().SingleAsync(e => e.Id == audit.Id, Ct)),
                Ct
            )
        );
    }
}
