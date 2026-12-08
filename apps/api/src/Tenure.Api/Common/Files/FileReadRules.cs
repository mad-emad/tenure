using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;

namespace Tenure.Api.Common.Files;

/// <summary>
/// "Allowed exactly when the caller may read the record it belongs to" (04-security.md SEC-52,
/// matrix Files). Pictures and logos are directory-level data that anyone signed in reads. A kind
/// without a module read rule answers Admin only.
/// </summary>
public sealed class FileReadRules(Access access, IEnumerable<IFileReadRule> rules)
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
            _ => rules
                .SingleOrDefault(rule => rule.OwnerKind == file.OwnerKind)
                ?.CanReadAsync(file.OwnerId, ct)
                ?? Task.FromResult(access.IsAdmin),
        };
}
