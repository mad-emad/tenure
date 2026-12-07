using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Organization.Domain;

/// <summary>A member of the organization's board on the About page; not an employee (03-data-model.md DM-33).</summary>
public sealed class BoardMember : ITenantOwned, IAudited
{
    public const int NameMaxLength = 150;

    private BoardMember() { } // for EF Core

    public BoardMember(string name, BoardMemberRole role)
    {
        Id = Guid.CreateVersion7();
        Change(name, role);
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public string Name { get; private set; } = "";
    public BoardMemberRole Role { get; private set; } = BoardMemberRole.Member;

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    public void Change(string name, BoardMemberRole role)
    {
        Name = name;
        Role = role;
    }
}
