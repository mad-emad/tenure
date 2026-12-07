using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.People.Domain;

/// <summary>
/// An Admin's record comment on a company or an employee profile, kept apart from the audit trail
/// (03-data-model.md DM-102, PPL-70). Exactly one of the two targets is set.
/// </summary>
public sealed class Comment : ITenantOwned, IAudited
{
    public const int BodyMaxLength = 2000;

    private Comment() { } // for EF Core

    private Comment(Guid? companyId, Guid? employeeId, Guid authorId, string body)
    {
        Id = Guid.CreateVersion7();
        CompanyId = companyId;
        EmployeeId = employeeId;
        AuthorId = authorId;
        Body = body;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public Guid? CompanyId { get; private set; }
    public Guid? EmployeeId { get; private set; }
    public Guid AuthorId { get; private set; }
    public string Body { get; private set; } = "";

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    public static Comment OnCompany(Guid companyId, Guid authorId, string body) =>
        new(companyId, null, authorId, body);

    public static Comment OnEmployee(Guid employeeId, Guid authorId, string body) =>
        new(null, employeeId, authorId, body);

    /// <summary>Only the author edits their comment (PPL-72); the handler checks who calls.</summary>
    public void Edit(string body) => Body = body;
}
