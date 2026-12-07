using System.Text.Json;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// How the contract states a nullable member whose type is an object (05-architecture.md API-67):
/// the member is "the object or null", so a response that always sets the object is not nullable
/// because another response may leave it out.
/// </summary>
[Trait("Kind", "Unit")]
public sealed class NullableObjectTests
{
    private static readonly JsonElement Schemas = JsonElement
        .Parse(File.ReadAllText(Path.Combine(RepositoryPaths.Root, "contracts", "openapi.json")))
        .GetProperty("components")
        .GetProperty("schemas");

    [Fact]
    [Trait("Req", "API-67")]
    public void No_shared_object_schema_is_itself_nullable()
    {
        var nullable = Schemas
            .EnumerateObject()
            .Where(schema =>
                schema.Value.TryGetProperty("type", out var type)
                && type.ValueKind == JsonValueKind.Array
                && type.EnumerateArray().Any(t => t.ValueEquals("null"))
                && type.EnumerateArray().Any(t => t.ValueEquals("object"))
            )
            .Select(schema => schema.Name);

        Assert.Empty(nullable);
    }

    [Fact]
    [Trait("Req", "API-67")]
    public void A_nullable_object_member_is_the_object_or_null()
    {
        var invitation = Member("CreateEmployeeResponse", "invitation");

        Assert.Equal(
            ["#/components/schemas/LinkDelivery", "null"],
            invitation
                .GetProperty("oneOf")
                .EnumerateArray()
                .Select(option =>
                    option.TryGetProperty("$ref", out var reference)
                        ? reference.GetString()
                        : option.GetProperty("type").GetString()
                ),
            StringComparer.Ordinal
        );
    }

    [Fact]
    [Trait("Req", "API-67")]
    public void An_object_member_that_is_always_set_is_not_nullable()
    {
        var delivery = Member("SendInvitationsItem", "delivery");

        Assert.Equal("#/components/schemas/LinkDelivery", delivery.GetProperty("$ref").GetString());
        Assert.Contains(
            "delivery",
            Schemas
                .GetProperty("SendInvitationsItem")
                .GetProperty("required")
                .EnumerateArray()
                .Select(name => name.GetString()),
            StringComparer.Ordinal
        );
    }

    private static JsonElement Member(string schema, string member) =>
        Schemas.GetProperty(schema).GetProperty("properties").GetProperty(member);
}
