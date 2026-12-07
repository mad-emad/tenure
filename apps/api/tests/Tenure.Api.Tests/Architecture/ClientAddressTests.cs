using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Tenure.Api.Common.Configuration;
using Tenure.Api.Common.RateLimiting;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// The client address that partitions the rate limits (04-security.md SEC-61, 08-self-hosting.md
/// HOST-96): the configured header only from a trusted peer, never <c>X-Forwarded-For</c>.
/// </summary>
[Trait("Kind", "Unit")]
public sealed class ClientAddressTests
{
    private const string Header = "X-Real-IP";

    [Theory]
    [Trait("Req", "SEC-61")]
    [InlineData("127.0.0.1")]
    [InlineData("10.1.2.3")]
    [InlineData("172.16.0.9")]
    [InlineData("172.31.255.1")]
    [InlineData("192.168.4.2")]
    [InlineData("fd12::1")]
    [InlineData("::1")]
    [InlineData("::ffff:10.0.0.7")]
    public void The_header_is_honoured_from_a_trusted_peer(string peer)
    {
        var context = Request(peer, (Header, "198.51.100.4"));

        Assert.Equal("198.51.100.4", Address(Header).Of(context));
    }

    [Theory]
    [Trait("Req", "SEC-61")]
    [InlineData("203.0.113.7")]
    [InlineData("172.32.0.1")]
    [InlineData("11.0.0.1")]
    [InlineData("2001:db8::1")]
    public void The_header_is_ignored_from_an_untrusted_peer(string peer)
    {
        var context = Request(peer, (Header, "198.51.100.4"));

        Assert.Equal(IPAddress.Parse(peer).ToString(), Address(Header).Of(context));
    }

    [Fact]
    [Trait("Req", "SEC-61")]
    public void X_forwarded_for_never_changes_the_address()
    {
        var withHeader = Request("10.0.0.2", ("X-Forwarded-For", "198.51.100.4"));
        var withoutHeader = Request("10.0.0.2", ("X-Forwarded-For", "198.51.100.4"));

        Assert.Equal("10.0.0.2", Address(Header).Of(withHeader));
        Assert.Equal("10.0.0.2", Address(null).Of(withoutHeader));
    }

    [Fact]
    [Trait("Req", "SEC-61")]
    public void No_configured_header_means_the_peer()
    {
        var context = Request("10.0.0.2", (Header, "198.51.100.4"));

        Assert.Equal("10.0.0.2", Address(null).Of(context));
    }

    [Fact]
    [Trait("Req", "SEC-61")]
    public void The_first_valid_address_in_the_header_wins()
    {
        var context = Request("10.0.0.2", (Header, "not-an-address, 198.51.100.4, 192.0.2.1"));

        Assert.Equal("198.51.100.4", Address(Header).Of(context));
    }

    private static ClientAddress Address(string? header) =>
        new(Options.Create(new HttpOptions { ClientIpHeader = header }));

    private static DefaultHttpContext Request(string peer, (string Name, string Value) header)
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse(peer);
        context.Request.Headers[header.Name] = header.Value;
        return context;
    }
}
