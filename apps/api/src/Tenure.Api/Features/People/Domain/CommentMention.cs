using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.People.Domain;

/// <summary>A person mentioned in a record comment; a link table (03-data-model.md DM-133).</summary>
public sealed class CommentMention : ITenantOwned
{
    private CommentMention() { } // for EF Core

    public CommentMention(Guid commentId, Guid employeeId, DateTimeOffset createdAt)
    {
        CommentId = commentId;
        EmployeeId = employeeId;
        CreatedAt = createdAt;
    }

    public Guid CommentId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public DateTimeOffset CreatedAt { get; private set; }
}
