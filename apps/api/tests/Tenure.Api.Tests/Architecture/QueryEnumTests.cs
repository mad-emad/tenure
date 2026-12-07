using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// An enum taken from the query string binds by its camelCase value in any case, refuses a number
/// or an unknown value with 400, and the contract lists its camelCase values (05-architecture.md
/// API-61, decision D78). A module declares a plain enum and writes no binding code, so the
/// convention is shown on test-only endpoints with both parameter shapes: a direct parameter and
/// a property of an <c>[AsParameters]</c> record, each required and nullable.
/// </summary>
[Trait("Kind", "Integration")]
public sealed class QueryEnumTests(QueryEnumTests.ProbeApi probe)
    : IClassFixture<QueryEnumTests.ProbeApi>
{
    private const string Direct = "/api/v1/probe/enums/direct";
    private const string Record = "/api/v1/probe/enums/record";
    private const string Many = "/api/v1/probe/enums/many";
    private const string ManyRecord = "/api/v1/probe/enums/many-record";

    private static readonly string[] Values = ["waiting", "paidOut", "partlyPaidBack"];

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static TheoryData<string> Routes => new(Direct, Record);

    public static TheoryData<string> ArrayRoutes => new(Many, ManyRecord);

    [Theory]
    [Trait("Req", "API-61")]
    [InlineData(Direct, "paidOut", "PaidOut")]
    [InlineData(Direct, "PAIDOUT", "PaidOut")]
    [InlineData(Direct, "partlypaidback", "PartlyPaidBack")]
    [InlineData(Direct, "Waiting", "Waiting")]
    [InlineData(Record, "paidOut", "PaidOut")]
    [InlineData(Record, "PAIDOUT", "PaidOut")]
    [InlineData(Record, "partlypaidback", "PartlyPaidBack")]
    [InlineData(Record, "Waiting", "Waiting")]
    public async Task An_enum_binds_by_its_camel_case_value_in_any_case(
        string route,
        string value,
        string bound
    )
    {
        using var client = AuthedClient.Anonymous(probe.Api);

        var required = await client.GetStringAsync($"{route}?status={value}", Ct);
        var both = await client.GetStringAsync($"{route}?status=waiting&previous={value}", Ct);

        Assert.Equal($"{bound}|", required);
        Assert.Equal($"Waiting|{bound}", both);
    }

    [Theory]
    [Trait("Req", "API-61")]
    [InlineData(Direct, "paid")]
    [InlineData(Direct, "1")]
    [InlineData(Direct, "-1")]
    [InlineData(Direct, "waiting,paidOut")]
    [InlineData(Direct, " paidOut")]
    [InlineData(Record, "paid")]
    [InlineData(Record, "1")]
    [InlineData(Record, "-1")]
    [InlineData(Record, "waiting,paidOut")]
    [InlineData(Record, " paidOut")]
    public async Task A_number_or_an_unknown_value_is_a_malformed_request(
        string route,
        string value
    )
    {
        using var client = AuthedClient.Anonymous(probe.Api);
        var escaped = Uri.EscapeDataString(value);

        using var required = await client.GetAsync($"{route}?status={escaped}", Ct);
        using var nullable = await client.GetAsync(
            $"{route}?status=waiting&previous={escaped}",
            Ct
        );

        await Problems.AssertAsync(required, HttpStatusCode.BadRequest, "common.malformed_request");
        await Problems.AssertAsync(nullable, HttpStatusCode.BadRequest, "common.malformed_request");
    }

    [Theory]
    [Trait("Req", "API-61")]
    [MemberData(nameof(Routes))]
    public async Task A_missing_required_enum_is_a_malformed_request(string route)
    {
        using var client = AuthedClient.Anonymous(probe.Api);

        using var response = await client.GetAsync($"{route}?previous=waiting", Ct);

        await Problems.AssertAsync(response, HttpStatusCode.BadRequest, "common.malformed_request");
    }

    [Theory]
    [Trait("Req", "API-61")]
    [MemberData(nameof(Routes))]
    public async Task The_contract_lists_the_camel_case_values_as_a_string_enum(string route)
    {
        using var client = AuthedClient.Anonymous(probe.Api);

        var document = JsonElement.Parse(await client.GetStringAsync("/api/v1/openapi.json", Ct));

        var parameters = document
            .GetProperty("paths")
            .GetProperty(route)
            .GetProperty("get")
            .GetProperty("parameters")
            .EnumerateArray()
            .ToDictionary(p => p.GetProperty("name").GetString()!, StringComparer.Ordinal);
        Assert.Equal(
            ["previous", "status"],
            parameters.Keys.Order(StringComparer.Ordinal),
            StringComparer.Ordinal
        );
        Assert.True(parameters["status"].GetProperty("required").GetBoolean());
        Assert.False(
            parameters["previous"].TryGetProperty("required", out var optional)
                && optional.GetBoolean()
        );
        foreach (var parameter in parameters.Values)
        {
            var schema = parameter.GetProperty("schema");
            Assert.Equal("string", schema.GetProperty("type").GetString());
            Assert.Equal(
                Values,
                schema.GetProperty("enum").EnumerateArray().Select(v => v.GetString()),
                StringComparer.Ordinal
            );
        }
    }

    [Theory]
    [Trait("Req", "API-61")]
    [MemberData(nameof(ArrayRoutes))]
    public async Task Every_value_of_an_enum_array_binds_by_its_camel_case_value(string route)
    {
        using var client = AuthedClient.Anonymous(probe.Api);

        var many = await client.GetStringAsync($"{route}?status=paidOut&status=WAITING", Ct);
        var none = await client.GetStringAsync(route, Ct);

        Assert.Equal("PaidOut,Waiting", many);
        Assert.Equal("", none);
    }

    [Theory]
    [Trait("Req", "API-61")]
    [InlineData(Many, "0")]
    [InlineData(Many, "99")]
    [InlineData(Many, "paid")]
    [InlineData(ManyRecord, "0")]
    [InlineData(ManyRecord, "99")]
    [InlineData(ManyRecord, "paid")]
    public async Task A_number_or_an_unknown_value_in_an_enum_array_is_a_malformed_request(
        string route,
        string value
    )
    {
        using var client = AuthedClient.Anonymous(probe.Api);

        using var response = await client.GetAsync($"{route}?status=waiting&status={value}", Ct);

        await Problems.AssertAsync(response, HttpStatusCode.BadRequest, "common.malformed_request");
    }

    [Theory]
    [Trait("Req", "API-61")]
    [MemberData(nameof(ArrayRoutes))]
    public async Task The_contract_lists_an_enum_arrays_camel_case_values(string route)
    {
        using var client = AuthedClient.Anonymous(probe.Api);

        var document = JsonElement.Parse(await client.GetStringAsync("/api/v1/openapi.json", Ct));

        var schema = Assert
            .Single(
                document
                    .GetProperty("paths")
                    .GetProperty(route)
                    .GetProperty("get")
                    .GetProperty("parameters")
                    .EnumerateArray()
            )
            .GetProperty("schema");
        Assert.Equal("array", schema.GetProperty("type").GetString());
        var items = schema.GetProperty("items");
        Assert.Equal("string", items.GetProperty("type").GetString());
        Assert.Equal(
            Values,
            items.GetProperty("enum").EnumerateArray().Select(v => v.GetString()),
            StringComparer.Ordinal
        );
    }

    public enum Payout
    {
        Waiting,
        PaidOut,
        PartlyPaidBack,
    }

    public sealed record Filter
    {
        public required Payout Status { get; init; }

        public Payout? Previous { get; init; }
    }

    public sealed record ManyFilter
    {
        public Payout[]? Status { get; init; }
    }

    /// <summary>The real API, with its document served, and two test-only endpoints.</summary>
    public sealed class ProbeApi : IAsyncLifetime
    {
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

        private static void Map(IEndpointRouteBuilder app)
        {
            app.MapGet(Direct, (Payout status, Payout? previous) => $"{status}|{previous}")
                .AllowAnonymous();
            app.MapGet(Record, ([AsParameters] Filter filter) =>
                    $"{filter.Status}|{filter.Previous}"
                )
                .AllowAnonymous();
            app.MapGet(Many, (Payout[]? status) => string.Join(',', status ?? [])).AllowAnonymous();
            app.MapGet(ManyRecord, ([AsParameters] ManyFilter filter) =>
                    string.Join(',', filter.Status ?? [])
                )
                .AllowAnonymous();
        }
    }
}
