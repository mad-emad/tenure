namespace Tenure.Api.Common.Persistence;

/// <summary>
/// The four audit columns of 03-data-model.md DM-14. <see cref="AuditInterceptor"/> sets them
/// through the change tracker, so entities keep private setters (05-architecture.md API-29).
/// </summary>
public interface IAudited
{
    public DateTimeOffset CreatedAt { get; }

    public Guid? CreatedBy { get; }

    public DateTimeOffset UpdatedAt { get; }

    public Guid? UpdatedBy { get; }
}
