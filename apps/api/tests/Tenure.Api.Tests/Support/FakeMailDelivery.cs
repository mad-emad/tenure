using System.Collections.Concurrent;
using MimeKit;
using Tenure.Api.Common.Email;

namespace Tenure.Api.Tests.Support;

/// <summary>The in-memory outgoing mail of 07-testing.md TEST-02: messages are kept, never sent.</summary>
public sealed class FakeMailDelivery : IMailDelivery
{
    public ConcurrentQueue<MimeMessage> Sent { get; } = new();

    public Task SendAsync(MimeMessage message, CancellationToken ct)
    {
        Sent.Enqueue(message);
        return Task.CompletedTask;
    }

    /// <summary>The messages sent to one address, which tests make unique across the run.</summary>
    public IReadOnlyList<MimeMessage> To(string address) =>
        [
            .. Sent.Where(m =>
                m.To.Mailboxes.Any(b =>
                    string.Equals(b.Address, address, StringComparison.OrdinalIgnoreCase)
                )
            ),
        ];
}
