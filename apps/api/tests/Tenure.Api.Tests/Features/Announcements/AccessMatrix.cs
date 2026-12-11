using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Announcements;

/// <summary>The Announcements module's rows of the permission matrix (04-security.md AUTHZ-20).</summary>
public sealed class AnnouncementsAccessMatrix : IAccessMatrix
{
    private static readonly AccessRow[] Entries =
    [
        // Feed, detail, mentionable picker and likes: anyone signed in (audience checked per record).
        new("GET", "/api/v1/announcements", AccessWords.Any),
        new("GET", "/api/v1/announcements/mentionable", AccessWords.Any),
        new("GET", "/api/v1/announcements/{id:guid}", AccessWords.Any),
        new("GET", "/api/v1/announcements/{id:guid}/likes", AccessWords.Any),
        new("GET", "/api/v1/announcements/{id:guid}/mentionable", AccessWords.Any),
        // Posting is Admin-only (ANN-01).
        new("POST", "/api/v1/announcements", AccessWords.Admin),
        // Editing and attachments are author-only, even if no longer Admin (ANN-07).
        new("PUT", "/api/v1/announcements/{id:guid}", AccessWords.Self),
        new("POST", "/api/v1/announcements/{id:guid}/attachments", AccessWords.Self),
        new(
            "DELETE",
            "/api/v1/announcements/{id:guid}/attachments/{attachmentId:guid}",
            AccessWords.Self
        ),
        // Deleting is author or any Admin (ANN-08).
        new("DELETE", "/api/v1/announcements/{id:guid}", AccessWords.Self | AccessWords.Admin),
        // Likes on announcements: anyone who can see it (ANN-13).
        new("POST", "/api/v1/announcements/{id:guid}/like", AccessWords.Any),
        new("DELETE", "/api/v1/announcements/{id:guid}/like", AccessWords.Any),
        // Comments, replies, comment likes and attachments (ANN-10 to ANN-14).
        new("GET", "/api/v1/announcements/{id:guid}/comments", AccessWords.Any),
        new("POST", "/api/v1/announcements/{id:guid}/comments", AccessWords.Any),
        new("PUT", "/api/v1/announcements/{id:guid}/comments/{commentId:guid}", AccessWords.Self),
        new(
            "DELETE",
            "/api/v1/announcements/{id:guid}/comments/{commentId:guid}",
            AccessWords.Self | AccessWords.Admin
        ),
        new(
            "POST",
            "/api/v1/announcements/{id:guid}/comments/{commentId:guid}/like",
            AccessWords.Any
        ),
        new(
            "DELETE",
            "/api/v1/announcements/{id:guid}/comments/{commentId:guid}/like",
            AccessWords.Any
        ),
        new(
            "GET",
            "/api/v1/announcements/{id:guid}/comments/{commentId:guid}/likes",
            AccessWords.Any
        ),
        new(
            "POST",
            "/api/v1/announcements/{id:guid}/comments/{commentId:guid}/attachments",
            AccessWords.Self
        ),
        new(
            "DELETE",
            "/api/v1/announcements/{id:guid}/comments/{commentId:guid}/attachments/{attachmentId:guid}",
            AccessWords.Self
        ),
    ];

    public IEnumerable<AccessRow> Rows => Entries;
}
