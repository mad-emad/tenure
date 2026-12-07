using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.People.RecordComments;

/// <summary>
/// The mentions of a record comment: only Admins may be mentioned (PPL-71, X-83); the mention
/// rows follow the text, and each newly mentioned Admin other than the author is notified.
/// </summary>
public sealed class RecordCommentWriter(AppDbContext db, INotifier notifier, TimeProvider clock)
{
    public async Task SyncMentionsAsync(Comment comment, CancellationToken ct)
    {
        var mentioned = Mentions.IdsIn(comment.Body);
        var admins = await db.Set<Account>()
            .Where(a => mentioned.Contains(a.Id) && a.Kind == AccountKind.Admin)
            .Select(a => a.Id)
            .ToListAsync(ct);
        if (admins.Count != mentioned.Count)
        {
            throw new InvalidRequestException("body", "You can mention Admins only.");
        }

        var existing = await db.Set<CommentMention>()
            .Where(m => m.CommentId == comment.Id)
            .ToListAsync(ct);
        db.RemoveRange(existing.Where(m => !mentioned.Contains(m.EmployeeId)));
        var now = clock.GetUtcNow();
        foreach (var id in mentioned.Where(id => existing.TrueForAll(m => m.EmployeeId != id)))
        {
            db.Add(new CommentMention(comment.Id, id, now));
            if (id != comment.AuthorId)
            {
                notifier.Notify(
                    id,
                    NotificationKind.MentionedInComment,
                    comment.EmployeeId is { } employeeId
                        ? new NotificationTarget(nameof(Employee), employeeId)
                        : new NotificationTarget("Company", comment.CompanyId!.Value)
                );
            }
        }
    }

    /// <summary>The response for one comment, read back after it is saved.</summary>
    public async Task<RecordCommentResponse> ReadAsync(
        Guid commentId,
        Guid callerId,
        CancellationToken ct
    ) =>
        await RecordCommentQueries
            .Responses(db, db.Set<Comment>().Where(c => c.Id == commentId), callerId)
            .SingleAsync(ct);
}
