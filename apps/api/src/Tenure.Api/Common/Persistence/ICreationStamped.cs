namespace Tenure.Api.Common.Persistence;

/// <summary>
/// The single timestamp and actor of an append-only table (03-data-model.md DM-16), set by
/// <see cref="AuditInterceptor"/> when the row is added.
/// </summary>
public interface ICreationStamped
{
    public DateTimeOffset CreatedAt { get; }

    public Guid? CreatedBy { get; }
}
