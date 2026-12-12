using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Demo;

/// <summary>The Demo module's rows of the permission matrix (04-security.md AUTHZ-20).</summary>
public sealed class DemoAccessMatrix : IAccessMatrix
{
    public IEnumerable<AccessRow> Rows =>
        [
            // Starting and describing a demo needs no session (SEC-38, DEMO-33); without the demo
            // enabled, as here, they answer 404 to everyone (DEMO-04).
            new("GET", "/api/v1/demo", AccessWords.Anonymous),
            new("POST", "/api/v1/demo", AccessWords.Anonymous),
            new("POST", "/api/v1/demo/start-over", AccessWords.Anonymous),
            // Only a demo session switches or lists samples; no real organization's caller may
            // (SEC-39, DEMO-43). Their demo cases are in SwitchDemoPersonTests and
            // ListDemoSamplesTests.
            new("POST", "/api/v1/demo/switch", AccessWords.None),
            new("GET", "/api/v1/demo/samples", AccessWords.None),
        ];
}
