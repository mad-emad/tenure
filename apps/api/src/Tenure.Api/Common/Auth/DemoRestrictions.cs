using Tenure.Api.Common.Errors;
using Tenure.Api.Features.Demo;

namespace Tenure.Api.Common.Auth;

/// <summary>
/// The demo refusals a module raises without referencing the Demo module (05-architecture.md
/// API-07): password features (04-security.md SEC-40) are refused in a demo organization.
/// </summary>
public static class DemoRestrictions
{
    /// <summary>403 <c>demo.feature_disabled</c>.</summary>
    public static DomainException FeatureDisabled() => new(DemoErrors.FeatureDisabled);
}
