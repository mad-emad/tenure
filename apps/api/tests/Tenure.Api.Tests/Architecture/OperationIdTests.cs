using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// Each described operation is named after its use-case class, and the names are unique
/// (05-architecture.md API-68).
/// </summary>
[Trait("Kind", "Unit")]
public sealed class OperationIdTests
{
    [Fact]
    [Trait("Req", "API-68")]
    public void Every_operation_id_is_its_use_case_class_name()
    {
        var violations = Described()
            .Select(e => (e.Info, Name: NameOf(e.Info.Endpoint), Owner: UseCaseOf(e.Handler)))
            .Where(e => !string.Equals(e.Name, e.Owner, StringComparison.Ordinal))
            .Select(e => $"{e.Info}: operationId {e.Name ?? "(none)"}, use case {e.Owner}");

        Assert.Empty(violations);
    }

    [Fact]
    [Trait("Req", "API-68")]
    public void Operation_ids_are_unique()
    {
        var duplicates = Described()
            .Select(e => e.Info.Endpoint)
            .Distinct()
            .GroupBy(NameOf, StringComparer.Ordinal)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key);

        Assert.Empty(duplicates);
    }

    [Fact]
    [Trait("Req", "API-68")]
    public void Every_operation_has_one_tag()
    {
        var violations = Described()
            .Where(e =>
                e.Info.Endpoint.Metadata.GetOrderedMetadata<ITagsMetadata>()
                    .SelectMany(t => t.Tags)
                    .Distinct(StringComparer.Ordinal)
                    .Count() != 1
            )
            .Select(e => e.Info.ToString());

        Assert.Empty(violations);
    }

    private static IEnumerable<(EndpointInfo Info, MethodInfo Handler)> Described() =>
        EndpointCatalog
            .All.Where(e =>
                e.Endpoint.Metadata.GetMetadata<IExcludeFromDescriptionMetadata>()
                    is not { ExcludeFromDescription: true }
            )
            .Select(e => (e, e.Endpoint.Metadata.GetMetadata<MethodInfo>()))
            .Where(e => e.Item2 is not null)
            .Select(e => (e.e, e.Item2!));

    private static string? NameOf(RouteEndpoint endpoint) =>
        endpoint.Metadata.GetMetadata<IEndpointNameMetadata>()?.EndpointName;

    // A lambda handler lives in a compiler-made class nested in the use case.
    private static string UseCaseOf(MethodInfo handler)
    {
        var type = handler.DeclaringType!;
        while (type.IsDefined(typeof(CompilerGeneratedAttribute)) && type.DeclaringType is not null)
        {
            type = type.DeclaringType;
        }

        return type.Name;
    }
}
