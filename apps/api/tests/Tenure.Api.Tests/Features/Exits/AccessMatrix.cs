using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Exits;

/// <summary>The Exits module's rows of the permission matrix (04-security.md AUTHZ-20).</summary>
public sealed class ExitsAccessMatrix : IAccessMatrix
{
    public IEnumerable<AccessRow> Rows =>
        [
            // Self resignation: signed-in person only (EXIT-01, EXIT-30).
            new("GET", "/api/v1/me/exit", AccessWords.Self),
            new("POST", "/api/v1/me/exit", AccessWords.Self),
            // Admin exit list, counts and termination filing (EXIT-02, EXIT-31, EXIT-32).
            new("GET", "/api/v1/exits", AccessWords.Admin),
            new("GET", "/api/v1/exits/counts", AccessWords.Admin),
            new("POST", "/api/v1/exits", AccessWords.Admin),
            // Request detail, filer edits/withdraw/attachments, Admin decisions (EXIT-05 to EXIT-31).
            new("GET", "/api/v1/exits/{id:guid}", AccessWords.Self | AccessWords.Admin),
            new("PUT", "/api/v1/exits/{id:guid}", AccessWords.Self),
            new("POST", "/api/v1/exits/{id:guid}/withdraw", AccessWords.Self),
            new("POST", "/api/v1/exits/{id:guid}/approve", AccessWords.Admin),
            new("POST", "/api/v1/exits/{id:guid}/reject", AccessWords.Admin),
            new("POST", "/api/v1/exits/{id:guid}/attachments", AccessWords.Self),
            new(
                "DELETE",
                "/api/v1/exits/{id:guid}/attachments/{attachmentId:guid}",
                AccessWords.Self
            ),
        ];
}
