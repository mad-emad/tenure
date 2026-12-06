using System.Net;
using Microsoft.Extensions.Options;
using Tenure.Api.Common.Configuration;

namespace Tenure.Api.Common.RateLimiting;

/// <summary>
/// The client address of 04-security.md SEC-61 and 08-self-hosting.md HOST-96: the first valid
/// address in the configured header, only from a peer in a private range or loopback; otherwise
/// the peer. <c>X-Forwarded-For</c> is never read. Used only to partition rate limits.
/// </summary>
public sealed class ClientAddress(IOptions<HttpOptions> options)
{
    public string Of(HttpContext context)
    {
        var peer = context.Connection.RemoteIpAddress;
        var header = options.Value.ClientIpHeader;
        if (
            !string.IsNullOrWhiteSpace(header)
            && peer is not null
            && IsTrustedPeer(peer)
            && context.Request.Headers.TryGetValue(header, out var values)
        )
        {
            foreach (var candidate in values.SelectMany(v => (v ?? "").Split(',')))
            {
                if (IPAddress.TryParse(candidate.Trim(), out var address))
                {
                    return address.ToString();
                }
            }
        }

        return peer?.ToString() ?? "unknown";
    }

    /// <summary>10.0.0.0/8, 172.16.0.0/12, 192.168.0.0/16, fc00::/7 and loopback (HOST-96).</summary>
    public static bool IsTrustedPeer(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (IPAddress.IsLoopback(address))
        {
            return true;
        }

        var bytes = address.GetAddressBytes();
        return bytes.Length == 4
            ? bytes[0] == 10
                || (bytes[0] == 172 && bytes[1] is >= 16 and <= 31)
                || (bytes[0] == 192 && bytes[1] == 168)
            : (bytes[0] & 0xFE) == 0xFC;
    }
}
