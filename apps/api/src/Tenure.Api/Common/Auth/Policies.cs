using Microsoft.AspNetCore.Authorization;

namespace Tenure.Api.Common.Auth;

/// <summary>
/// The complete set of authorization policies (04-security.md AUTHZ-03). No module registers its
/// own. The fallback policy denies every request (AUTHZ-01); the default is <see cref="SignedIn"/>
/// (AUTHZ-04).
/// </summary>
public static class Policies
{
    public const string SignedIn = nameof(SignedIn);
    public const string HasDirectReports = nameof(HasDirectReports);
    public const string Admin = nameof(Admin);
    public const string Compensation = nameof(Compensation);
    public const string DemoOrganization = nameof(DemoOrganization);

    public static readonly IReadOnlyList<string> All =
    [
        SignedIn,
        HasDirectReports,
        Admin,
        Compensation,
        DemoOrganization,
    ];

    internal static void Register(AuthorizationBuilder authorization)
    {
        var signedIn = new AuthorizationPolicyBuilder(SessionCookie.Scheme)
            .AddRequirements(new CallerRequirement(SignedIn, _ => true))
            .Build();

        authorization
            .SetDefaultPolicy(signedIn)
            .SetFallbackPolicy(
                new AuthorizationPolicyBuilder().AddRequirements(new DenyAllRequirement()).Build()
            )
            .AddPolicy(SignedIn, signedIn)
            .AddPolicy(HasDirectReports, policy =>
                policy.Combine(signedIn).AddRequirements(new DirectReportsRequirement())
            )
            .AddPolicy(Admin, policy =>
                policy
                    .Combine(signedIn)
                    .AddRequirements(new CallerRequirement(Admin, u => u.IsAdmin))
            )
            .AddPolicy(Compensation, policy =>
                policy
                    .Combine(signedIn)
                    .AddRequirements(
                        new CallerRequirement(Compensation, u =>
                            u.IsAdmin && u.HasCompensationPermission
                        )
                    )
            )
            .AddPolicy(DemoOrganization, policy =>
                policy
                    .Combine(signedIn)
                    .AddRequirements(
                        new CallerRequirement(DemoOrganization, u => u.IsDemoOrganization)
                    )
            );
    }
}
