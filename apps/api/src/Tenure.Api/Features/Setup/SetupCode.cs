using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Tenure.Api.Common.Configuration;

namespace Tenure.Api.Features.Setup;

/// <summary>
/// The first-run setup code (04-security.md SEC-32, 08-self-hosting.md HOST-52, HOST-53): the
/// configured one, or one generated in memory and logged once. Discarded when setup succeeds.
/// </summary>
public sealed partial class SetupCode(
    IOptions<SetupOptions> options,
    IOptions<TenureOptions> tenure,
    ILogger<SetupCode> logger
)
{
    private const string Alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ"; // Crockford base32
    private const int Length = 20; // 100 bits
    private const int GroupLength = 4;

    private readonly Lock _gate = new();
    private string? _generated;
    private bool _discarded;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(options.Value.Code);

    /// <summary>Generates and logs the code when none is configured; does nothing after the first call.</summary>
    public void EnsureIssued()
    {
        lock (_gate)
        {
            if (IsConfigured || _generated is not null || _discarded)
            {
                return;
            }

            _generated = Generate();
            // The one secret Tenure ever logs (SEC-32, CFG-04).
            LogGenerated(logger, tenure.Value.Origin, _generated);
        }
    }

    /// <summary>Constant-time comparison that ignores hyphens and letter case (HOST-53).</summary>
    public bool Matches(string? candidate)
    {
        string? expected;
        lock (_gate)
        {
            if (_discarded)
            {
                return false;
            }

            expected = IsConfigured ? options.Value.Code : _generated;
        }

        if (expected is null || candidate is null)
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(Canonical(expected)),
            Encoding.UTF8.GetBytes(Canonical(candidate))
        );
    }

    /// <summary>Setup succeeded: no code works any more until the process restarts (HOST-57).</summary>
    public void Discard()
    {
        lock (_gate)
        {
            _generated = null;
            _discarded = true;
        }
    }

    internal static string Generate()
    {
        var builder = new StringBuilder(Length + (Length / GroupLength) - 1);
        for (var i = 0; i < Length; i++)
        {
            if (i > 0 && i % GroupLength == 0)
            {
                builder.Append('-');
            }

            builder.Append(Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)]);
        }

        return builder.ToString();
    }

    private static string Canonical(string code) =>
        code.Replace("-", "", StringComparison.Ordinal).ToUpperInvariant();

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "First-run setup: open {PublicUrl}/setup and enter the code {SetupCode}"
    )]
    private static partial void LogGenerated(ILogger logger, string publicUrl, string setupCode);
}
