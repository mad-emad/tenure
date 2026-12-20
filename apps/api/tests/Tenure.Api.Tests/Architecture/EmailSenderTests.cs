using MailKit;
using MailKit.Security;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MimeKit;
using Tenure.Api.Common.Configuration;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Email;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// A send that fails in any way answers <c>false</c>, so the caller shows the link to copy
/// instead of failing the request (05-architecture.md §3.4 IEmailSender, 08-self-hosting.md HOST-72).
/// </summary>
[Trait("Kind", "Unit")]
public sealed class EmailSenderTests
{
    public static TheoryData<Exception> Failures =>
        new()
        {
            new SslHandshakeException("The certificate is not trusted."),
            new ServiceNotConnectedException(),
            new ServiceNotAuthenticatedException(),
            new IOException("The connection was reset."),
        };

    [Theory]
    [Trait("Req", "HOST-72")]
    [MemberData(nameof(Failures))]
    public async Task A_failed_send_answers_false(Exception failure)
    {
        var sender = Sender(new FailingDelivery(failure));

        var sent = await sender.TrySendAsync(Message("someone@example.com"), Ct);

        Assert.False(sent);
    }

    [Fact]
    [Trait("Req", "HOST-72")]
    public async Task An_address_that_does_not_parse_answers_false()
    {
        var sender = Sender(new FailingDelivery(new InvalidOperationException("Not reached.")));

        Assert.False(await sender.TrySendAsync(Message("not an address"), Ct));
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // No organization is entered, so the demo check never reads the database.
    private static EmailSender Sender(IMailDelivery delivery) =>
        new(
            Options.Create(
                new EmailOptions { Host = "smtp.example.com", From = "Tenure <tenure@example.com>" }
            ),
            delivery,
            new EmailOutbox(null!, NullLogger<EmailOutbox>.Instance),
            new TenantContext(),
            null!,
            NullLogger<EmailSender>.Instance
        );

    private static EmailMessage Message(string to) =>
        new(to, "Your invitation", "Open the link.", "<p>Open the link.</p>");

    private sealed class FailingDelivery(Exception failure) : IMailDelivery
    {
        public Task SendAsync(MimeMessage message, CancellationToken ct) =>
            Task.FromException(failure);
    }
}
