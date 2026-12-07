using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Tenure.Api.Common.Export;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// An export's <c>format</c> binds as the contract and the spec's example write it,
/// <c>?format=xlsx</c> (05-architecture.md API-61, API-64), and the contract lists its values. The
/// platform has no export endpoint of its own, so the binding is shown on a test-only one.
/// </summary>
[Trait("Kind", "Integration")]
public sealed class ExportFormatTests(ExportFormatTests.ProbeApi probe)
    : IClassFixture<ExportFormatTests.ProbeApi>
{
    private const string Export = "/api/v1/probe/export";
    private const string XlsxType =
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [Trait("Req", "API-64")]
    [InlineData("csv", "text/csv", ".csv")]
    [InlineData("xlsx", XlsxType, ".xlsx")]
    [InlineData("Xlsx", XlsxType, ".xlsx")]
    [InlineData("CSV", "text/csv", ".csv")]
    public async Task The_format_binds_in_any_case(string value, string mediaType, string extension)
    {
        using var client = AuthedClient.Anonymous(probe.Api);

        using var response = await client.GetAsync($"{Export}?format={value}", Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(mediaType, response.Content.Headers.ContentType?.MediaType);
        Assert.EndsWith(
            extension,
            response.Content.Headers.ContentDisposition?.FileNameStar,
            StringComparison.Ordinal
        );
    }

    [Theory]
    [Trait("Req", "API-61")]
    [InlineData("pdf")]
    [InlineData("1")]
    [InlineData("0")]
    [InlineData(" csv")]
    [InlineData("Csv,Xlsx")]
    [InlineData("")]
    public async Task Another_value_or_a_number_is_a_malformed_request(string value)
    {
        using var client = AuthedClient.Anonymous(probe.Api);

        using var response = await client.GetAsync($"{Export}?format={value}", Ct);

        await Problems.AssertAsync(response, HttpStatusCode.BadRequest, "common.malformed_request");
    }

    [Fact]
    [Trait("Req", "API-61")]
    public async Task The_contract_lists_the_formats_in_camel_case()
    {
        using var client = AuthedClient.Anonymous(probe.Api);

        var document = JsonElement.Parse(await client.GetStringAsync("/api/v1/openapi.json", Ct));

        var parameter = document
            .GetProperty("paths")
            .GetProperty(Export)
            .GetProperty("get")
            .GetProperty("parameters")
            .EnumerateArray()
            .Single(p =>
                string.Equals(p.GetProperty("name").GetString(), "format", StringComparison.Ordinal)
            );
        var format = parameter.GetProperty("schema");
        Assert.False(string.IsNullOrEmpty(parameter.GetProperty("description").GetString()));
        Assert.Equal("string", format.GetProperty("type").GetString());
        Assert.Equal(
            ["csv", "xlsx"],
            format.GetProperty("enum").EnumerateArray().Select(v => v.GetString()),
            StringComparer.Ordinal
        );
    }

    /// <summary>The real API, with its document served, and a test-only export endpoint.</summary>
    public sealed class ProbeApi : IAsyncLifetime
    {
        private static readonly ExportColumn<string>[] Columns = [new("Name", n => n)];

        public ApiFactory Api { get; private set; } = null!;

        public async ValueTask InitializeAsync() =>
            Api = new ApiFactory(
                await TestDatabase.SharedAsync(),
                settings: new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["Tenure:ApiReference:Enabled"] = "true",
                },
                endpoints: Map
            );

        public ValueTask DisposeAsync() => Api.DisposeAsync();

        private static void Map(IEndpointRouteBuilder app) =>
            app.MapGet(Export, (ExportFormat format) =>
                    Exporter.Write(["Ada"], Columns, format, "probe", TimeZoneInfo.Utc)
                )
                .AllowAnonymous();
    }
}
