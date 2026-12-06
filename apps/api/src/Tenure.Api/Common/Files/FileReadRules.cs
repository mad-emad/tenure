using Tenure.Api.Common.Auth;

namespace Tenure.Api.Common.Files;

/// <summary>
/// "Allowed exactly when the caller may read the record it belongs to" (04-security.md SEC-52,
/// matrix Files). Pictures and logos are directory-level data that anyone signed in reads. A kind
/// whose owning record is added by a later package answers Admin only here until that package
/// asks the integrator to add its rule through <see cref="Access"/>.
/// </summary>
public sealed class FileReadRules(Access access)
{
    public Task<bool> CanReadAsync(StoredFile file, CancellationToken ct) =>
        file.OwnerKind switch
        {
            FileOwnerKind.OrganizationLogo
            or FileOwnerKind.OrganizationHeroImage
            or FileOwnerKind.MilestoneImage
            or FileOwnerKind.BoardMemberPicture
            or FileOwnerKind.CompanyLogo
            or FileOwnerKind.EmployeePicture => Task.FromResult(true),
            _ => Task.FromResult(access.IsAdmin),
        };
}
