using MailKit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MimeKit;
using Tenure.Api.Common.Configuration;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Common.Email;

/// <summary>
/// The one email sender (08-self-hosting.md HOST-70 to HOST-74). A demo organization never sends,
/// decided by the entered organization's own flag (SEC-43). A failure is logged without the
/// recipient or the body.
/// </summary>
public sealed partial class EmailSender(
    IOptions<EmailOptions> options,
    IMailDelivery delivery,
    EmailOutbox queue,
    TenantContext tenant,
    AppDbContext db,
    ILogger<EmailSender> logger
) : IEmailSender
{
    public async Task<bool> TrySendAsync(EmailMessage message, CancellationToken ct)
    {
        var settings = options.Value;
        if (!settings.IsEnabled || await IsDemoAsync(ct))
        {
            return false;
        }

        try
        {
            var mime = new MimeMessage();
            mime.From.Add(MailboxAddress.Parse(settings.From!));
            mime.To.Add(MailboxAddress.Parse(message.To));
            mime.Subject = message.Subject;
            mime.Body = new BodyBuilder
            {
                TextBody = message.TextBody,
                HtmlBody = message.HtmlBody,
            }.ToMessageBody();
            await delivery.SendAsync(mime, ct);
            return true;
        }
        // Every way a send can fail answers false, so the caller shows the link instead (HOST-72).
        catch (Exception exception)
            when (exception
                    is MailKit.Net.Smtp.SmtpCommandException
                        or ProtocolException
                        or IOException
                        or OperationCanceledException
                        or System.Net.Sockets.SocketException
                        or MailKit.Security.AuthenticationException
                        or MailKit.Security.SslHandshakeException
                        or ServiceNotConnectedException
                        or ServiceNotAuthenticatedException
                        or ParseException
            )
        {
            var status = exception is MailKit.Net.Smtp.SmtpCommandException command
                ? (int)command.StatusCode
                : 0;
            LogSendFailed(logger, exception.GetType().Name, status);
            return false;
        }
    }

    public void Enqueue(EmailMessage message)
    {
        var organizationId = tenant.OrganizationId;
        queue.Enqueue(
            async (services, ct) =>
            {
                if (organizationId is { } id)
                {
                    services.GetRequiredService<TenantContext>().Enter(id);
                }

                await services.GetRequiredService<IEmailSender>().TrySendAsync(message, ct);
            }
        );
    }

    private async Task<bool> IsDemoAsync(CancellationToken ct) =>
        tenant.OrganizationId is { } id
        && await db.Set<Organization>().AnyAsync(o => o.Id == id && o.IsDemo, ct);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Email was not sent: {Failure}, SMTP status {Status}"
    )]
    private static partial void LogSendFailed(ILogger logger, string failure, int status);
}
