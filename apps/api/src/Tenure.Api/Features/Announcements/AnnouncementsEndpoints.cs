using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Features.Announcements.Comments;

namespace Tenure.Api.Features.Announcements;

public sealed class AnnouncementsEndpoints : IEndpointGroup
{
    public void AddServices(IServiceCollection services)
    {
        services.AddScoped<IFileReadRule, AnnouncementAttachmentFileReadRule>();
        services.AddScoped<IFileReadRule, AnnouncementCommentAttachmentFileReadRule>();
        services.AddScoped<IDemoSeed, AnnouncementsDemoSeed>();
    }

    public void Map(IEndpointRouteBuilder app)
    {
        var announcements = app.MapApiGroup("announcements", tag: "announcements");
        ListAnnouncements.Map(announcements);
        ListMentionablePeople.Map(announcements);
        GetAnnouncement.Map(announcements);
        CreateAnnouncement.Map(announcements);
        UpdateAnnouncement.Map(announcements);
        DeleteAnnouncement.Map(announcements);
        LikeAnnouncement.Map(announcements);
        UnlikeAnnouncement.Map(announcements);
        ListAnnouncementLikes.Map(announcements);
        ListAnnouncementMentionable.Map(announcements);
        AddAnnouncementAttachment.Map(announcements);
        DeleteAnnouncementAttachment.Map(announcements);

        ListAnnouncementComments.Map(announcements);
        CreateAnnouncementComment.Map(announcements);
        UpdateAnnouncementComment.Map(announcements);
        DeleteAnnouncementComment.Map(announcements);
        LikeAnnouncementComment.Map(announcements);
        UnlikeAnnouncementComment.Map(announcements);
        ListAnnouncementCommentLikes.Map(announcements);
        AddAnnouncementCommentAttachment.Map(announcements);
        DeleteAnnouncementCommentAttachment.Map(announcements);
    }
}
