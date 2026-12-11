using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Hiring;

/// <summary>The Hiring module's rows of the permission matrix (04-security.md AUTHZ-20).</summary>
public sealed class HiringAccessMatrix : IAccessMatrix
{
    public IEnumerable<AccessRow> Rows =>
        [
            // Candidates: Admins only (HIRE-02).
            new("GET", "/api/v1/candidates", AccessWords.Admin),
            new("POST", "/api/v1/candidates", AccessWords.Admin),
            new("GET", "/api/v1/candidates/{id:guid}", AccessWords.Admin),
            new("PUT", "/api/v1/candidates/{id:guid}", AccessWords.Admin),
            new("DELETE", "/api/v1/candidates/{id:guid}", AccessWords.Admin),
            new("POST", "/api/v1/candidates/{id:guid}/hire", AccessWords.Admin),
            // Candidate tasks: Admins manage; Admin or assigned feedback provider records feedback (HIRE-11, HIRE-12).
            new("POST", "/api/v1/candidates/{id:guid}/tasks", AccessWords.Admin),
            new("PUT", "/api/v1/candidates/{id:guid}/tasks/{taskId:guid}", AccessWords.Admin),
            new("DELETE", "/api/v1/candidates/{id:guid}/tasks/{taskId:guid}", AccessWords.Admin),
            new(
                "POST",
                "/api/v1/candidates/{id:guid}/tasks/{taskId:guid}/feedback",
                AccessWords.Self | AccessWords.Admin
            ),
            // Feedback requests: signed-in person sees only their own assigned tasks (HIRE-13).
            new("GET", "/api/v1/me/feedback-requests", AccessWords.Self),
            // Job offers: Admins manage terms, release, answer and documents; Compensation manages pay (HIRE-21).
            new("POST", "/api/v1/candidates/{id:guid}/offer", AccessWords.Admin),
            new("GET", "/api/v1/job-offers/{id:guid}", AccessWords.Admin),
            new("PUT", "/api/v1/job-offers/{id:guid}", AccessWords.Admin),
            new("DELETE", "/api/v1/job-offers/{id:guid}", AccessWords.Admin),
            new("GET", "/api/v1/job-offers/{id:guid}/pay", AccessWords.Compensation),
            new("PUT", "/api/v1/job-offers/{id:guid}/pay", AccessWords.Compensation),
            new("POST", "/api/v1/job-offers/{id:guid}/release", AccessWords.Admin),
            new("POST", "/api/v1/job-offers/{id:guid}/respond", AccessWords.Admin),
            new("POST", "/api/v1/job-offers/{id:guid}/documents", AccessWords.Admin),
            new(
                "DELETE",
                "/api/v1/job-offers/{id:guid}/documents/{documentId:guid}",
                AccessWords.Admin
            ),
        ];
}
