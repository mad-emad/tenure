using Tenure.Api.Common.Errors;
using Tenure.Api.Features.Demo;

namespace Tenure.Api.Common.Auth;

/// <summary>
/// The demo refusals a module raises without referencing the Demo module (05-architecture.md
/// API-07): password features (04-security.md SEC-40), the protected demo people, the people
/// limit and uploads (09-demo.md DEMO-22, DEMO-43, DEMO-55).
/// </summary>
public static class DemoRestrictions
{
    /// <summary>403 <c>demo.feature_disabled</c>.</summary>
    public static DomainException FeatureDisabled() => new(DemoErrors.FeatureDisabled);

    /// <summary>403 <c>demo.person_protected</c>: a change the three demo people may not undergo (DEMO-22, AUTHZ-21).</summary>
    public static DomainException PersonProtected() => new(DemoErrors.PersonProtected);

    /// <summary>403 <c>demo.uploads_disabled</c>: a file body sent in a demo organization (DEMO-43).</summary>
    public static DomainException UploadsDisabled() => new(DemoErrors.UploadsDisabled);

    /// <summary>422 <c>demo.people_limit</c>: a demo organization holds at most 100 people (DEMO-55).</summary>
    public static DomainException PeopleLimit() => new(DemoErrors.PeopleLimit);
}
