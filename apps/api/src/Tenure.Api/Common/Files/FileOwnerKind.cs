namespace Tenure.Api.Common.Files;

/// <summary>What a stored file belongs to (03-data-model.md DM-110).</summary>
public enum FileOwnerKind
{
    OrganizationLogo,
    OrganizationHeroImage,
    MilestoneImage,
    BoardMemberPicture,
    CompanyLogo,
    EmployeePicture,
    EmployeeDocumentFile,
    OrganizationDocumentFile,
    AssetImage,
    ExpenseItemAttachment,
    ExitRequestAttachment,
    JobOfferDocument,
    AnnouncementAttachment,
    AnnouncementCommentAttachment,
}
