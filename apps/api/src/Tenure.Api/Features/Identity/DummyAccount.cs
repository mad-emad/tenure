using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Tenure.Api.Features.Identity.Domain;

namespace Tenure.Api.Features.Identity;

/// <summary>
/// The fixed hash verified when no account or password exists, so the response time does not
/// reveal whether an account exists (04-security.md SEC-03). The hashed value is random, and the
/// hash is made once by the configured hasher so it costs what a real verification costs.
/// </summary>
internal static class DummyAccount
{
    private static readonly Account Instance = new(
        Guid.Empty,
        "nobody@example.com",
        AccountKind.Employee,
        hasCompensationPermission: false
    );

    private static readonly ConditionalWeakTable<IPasswordHasher<Account>, string> Hashes = [];

    public static void Verify(IPasswordHasher<Account> hasher, string password)
    {
        var hash = Hashes.GetValue(hasher, h =>
            h.HashPassword(Instance, Convert.ToBase64String(RandomNumberGenerator.GetBytes(24)))
        );
        hasher.VerifyHashedPassword(Instance, hash, password);
    }
}
