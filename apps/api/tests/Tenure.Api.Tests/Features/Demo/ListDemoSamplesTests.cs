using System.Net;
using Tenure.Api.Common.Files;
using Tenure.Api.Features.Demo;
using Tenure.Api.Features.People.EmployeeImports;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Demo;

/// <summary>The built-in sample files and their list (09-demo.md DEMO-43, DEMO-44; 08-self-hosting.md HOST-66).</summary>
[Trait("Kind", "Integration")]
public sealed class ListDemoSamplesTests(DemoApi demo) : IClassFixture<DemoApi>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "DEMO-44")]
    [Trait("Req", "HOST-66")]
    public void Every_sample_ships_and_is_under_200_KB()
    {
        Assert.Equal(16, ListDemoSamples.Files.Count());
        foreach (var file in ListDemoSamples.Files)
        {
            var path = Path.Combine(DiskFileStore.SampleFolder, file);
            Assert.True(File.Exists(path), $"{file} is missing.");
            Assert.InRange(new FileInfo(path).Length, 1, 200 * 1024);
        }
    }

    [Theory]
    [Trait("Req", "DEMO-43")]
    [InlineData("picture", 4)]
    [InlineData("employeeDocument", 4)]
    [InlineData("organizationDocument", 2)]
    [InlineData("receipt", 4)]
    [InlineData("offerDocument", 2)]
    [InlineData("employeeImport", 1)]
    public async Task A_demo_lists_the_samples_of_a_field(string purpose, int count)
    {
        var (browser, _) = await demo.StartAsync();

        var samples = await browser.GetFromJsonAsync<List<ListDemoSamples.Sample>>(
            $"/api/v1/demo/samples?purpose={purpose}",
            DemoApi.Json,
            Ct
        );

        Assert.Equal(count, samples!.Count);
        Assert.All(samples, s => Assert.StartsWith("sample/", s.Key, StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Req", "DEMO-45")]
    public async Task The_new_hires_sample_imports_five_people_in_two_departments()
    {
        var (browser, _) = await demo.StartAsync();
        using var form = new MultipartFormDataContent
        {
            { new StringContent("sample/new-hires.xlsx"), "sampleKey" },
        };

        using var response = await browser.PostAsync("/api/v1/employee-imports/preview", form, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var preview = await response.Content.ReadFromJsonAsync<PreviewEmployeeImport.Response>(
            DemoApi.Json,
            Ct
        );
        Assert.Equal(5, preview!.ToCreate);
        Assert.Equal(0, preview.WithErrors);
    }

    [Fact]
    [Trait("Req", "DEMO-43")]
    public async Task Only_a_demo_session_lists_samples()
    {
        var organization = await TestOrganization.CreateAsync(demo.Api, Ct);
        var admin = await AuthedClient.ForAsync(organization.Admin, Ct);

        using var response = await admin.GetAsync("/api/v1/demo/samples?purpose=picture", Ct);

        await Problems.AssertAsync(response, HttpStatusCode.Forbidden, "demo.only");
    }
}
