using Tenure.Api.Common.Files;
using Tenure.Api.Features.Announcements.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Announcements;

/// <summary>The Announcements module's part of the sweep type map (04-security.md ISO-18 step 8).</summary>
public sealed class AnnouncementsSweepMap : ISweepMap
{
    public IReadOnlyDictionary<string, Type> Routes { get; } =
        new Dictionary<string, Type>(StringComparer.Ordinal)
        {
            ["/api/v1/announcements"] = typeof(Announcement),
            ["/api/v1/announcements/{id}/attachments"] = typeof(StoredFile),
            ["/api/v1/announcements/{id}/comments"] = typeof(AnnouncementComment),
            ["/api/v1/announcements/{id}/comments/{commentId}/attachments"] = typeof(StoredFile),
        };

    // audienceIds is declared by LeaveSweepMap, so it is not repeated here (SweepMapTests).
    public IReadOnlyDictionary<string, Type> Members { get; } =
        new Dictionary<string, Type>(StringComparer.Ordinal)
        {
            ["parentCommentId"] = typeof(AnnouncementComment),
        };
}
