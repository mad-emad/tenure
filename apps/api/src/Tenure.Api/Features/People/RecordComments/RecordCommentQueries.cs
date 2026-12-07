using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.People.RecordComments;

/// <summary>Record comments projected into their response for one caller.</summary>
public static class RecordCommentQueries
{
    /// <summary>Projects already filtered and ordered comments; the order is kept.</summary>
    public static IQueryable<RecordCommentResponse> Responses(
        AppDbContext db,
        IQueryable<Comment> comments,
        Guid callerId
    ) =>
        from c in comments
        join author in db.Set<Employee>() on c.AuthorId equals author.Id
        select new RecordCommentResponse(
            c.Id,
            c.AuthorId,
            author.Name,
            c.Body,
            c.CreatedAt,
            c.UpdatedAt > c.CreatedAt ? c.UpdatedAt : null,
            (
                from m in db.Set<CommentMention>()
                join e in db.Set<Employee>() on m.EmployeeId equals e.Id
                where m.CommentId == c.Id
                orderby e.Name
                select new MentionedPerson(e.Id, e.Name)
            ).ToList(),
            new RecordCommentCapabilities(c.AuthorId == callerId, true)
        );
}
