using MimeKit;

namespace Tenure.Api.Common.Email;

/// <summary>Hands one message to the SMTP server; the test host replaces it with a recorder.</summary>
public interface IMailDelivery
{
    public Task SendAsync(MimeMessage message, CancellationToken ct);
}
