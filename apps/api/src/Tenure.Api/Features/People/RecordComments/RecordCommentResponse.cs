namespace Tenure.Api.Features.People.RecordComments;

/// <summary>
/// One record comment as an Admin reads it (PPL-70 to PPL-73): the stored text with its mention
/// tokens, the current names of the people it mentions (X-83), and what the caller may do.
/// </summary>
public sealed record RecordCommentResponse(
    Guid Id,
    Guid AuthorId,
    string AuthorName,
    string Body,
    DateTimeOffset CreatedAt,
    DateTimeOffset? EditedAt,
    IReadOnlyList<MentionedPerson> Mentions,
    RecordCommentCapabilities Can
);

public sealed record MentionedPerson(Guid Id, string Name);

public sealed record RecordCommentCapabilities(bool Edit, bool Delete);
