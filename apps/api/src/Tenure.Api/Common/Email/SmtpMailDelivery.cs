using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using Tenure.Api.Common.Configuration;

namespace Tenure.Api.Common.Email;

/// <summary>SMTP through MailKit with a 10-second timeout and no retry (08-self-hosting.md HOST-73).</summary>
public sealed class SmtpMailDelivery(IOptions<EmailOptions> options) : IMailDelivery
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    public async Task SendAsync(MimeMessage message, CancellationToken ct)
    {
        var settings = options.Value;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(Timeout);
        using var client = new SmtpClient { Timeout = (int)Timeout.TotalMilliseconds };
        var security = settings.Security switch
        {
            EmailSecurity.SslOnConnect => SecureSocketOptions.SslOnConnect,
            EmailSecurity.None => SecureSocketOptions.None,
            _ => SecureSocketOptions.StartTls,
        };
        await client.ConnectAsync(settings.Host!, settings.Port, security, timeout.Token);
        if (!string.IsNullOrWhiteSpace(settings.Username))
        {
            await client.AuthenticateAsync(
                settings.Username,
                settings.Password ?? "",
                timeout.Token
            );
        }

        await client.SendAsync(new MailKit.SendRequest(message), timeout.Token);
        await client.DisconnectAsync(quit: true, timeout.Token);
    }
}
