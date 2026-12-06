using System.Text.Json;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Setup;

/// <summary>
/// What the contract tells the setup form (08-self-hosting.md §6.2): the field limits and the
/// server's currency list, which the generated client carries to the web app.
/// </summary>
[Trait("Kind", "Unit")]
public sealed class SetupContractTests
{
    private static readonly JsonElement Request = JsonElement
        .Parse(File.ReadAllText(Path.Combine(RepositoryPaths.Root, "contracts", "openapi.json")))
        .GetProperty("components")
        .GetProperty("schemas")
        .GetProperty("CompleteSetupRequest")
        .GetProperty("properties");

    [Theory]
    [Trait("Req", "HOST-58")]
    [InlineData("organizationName", 100)]
    [InlineData("companyLegalName", 150)]
    [InlineData("adminName", 100)]
    [InlineData("adminEmail", 254)]
    public void The_contract_states_the_maximum_lengths_of_the_setup_form(
        string member,
        int maxLength
    )
    {
        Assert.Equal(maxLength, Request.GetProperty(member).GetProperty("maxLength").GetInt32());
    }

    [Fact]
    [Trait("Req", "HOST-58")]
    public void The_contract_lists_exactly_the_servers_currencies_in_order()
    {
        var listed = Request
            .GetProperty("currency")
            .GetProperty("enum")
            .EnumerateArray()
            .Select(value => value.GetString() ?? "");

        Assert.Equal(
            Currencies.Allowed.Order(StringComparer.Ordinal),
            listed,
            StringComparer.Ordinal
        );
    }
}
