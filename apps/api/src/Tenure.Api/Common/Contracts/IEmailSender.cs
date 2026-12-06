namespace Tenure.Api.Common.Contracts;

/// <summary>Outgoing email (08-self-hosting.md HOST-70 to HOST-74).</summary>
public interface IEmailSender
{
    /// <summary>
    /// Sends now. False when SMTP is not configured, the entered organization is a demo
    /// organization, or the send failed; the caller then shows the link to copy (HOST-72).
    /// </summary>
    public Task<bool> TrySendAsync(EmailMessage message, CancellationToken ct);

    /// <summary>Hands the message to the in-process queue, so the response does not wait on mail (SEC-23).</summary>
    public void Enqueue(EmailMessage message);
}
