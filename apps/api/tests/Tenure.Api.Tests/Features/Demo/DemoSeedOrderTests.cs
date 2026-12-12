using System.Reflection;
using System.Runtime.CompilerServices;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Features.Demo;

namespace Tenure.Api.Tests.Features.Demo;

/// <summary>The order of the demo seeds is the one list in <c>DemoSeedOrder</c> (05-architecture.md API-41).</summary>
[Trait("Kind", "Unit")]
public sealed class DemoSeedOrderTests
{
    private static readonly IReadOnlyList<int> Recorded =
    [
        .. typeof(DemoSeedOrder)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral)
            .Select(f => (int)f.GetRawConstantValue()!),
    ];

    // Order is a constant expression in every seed, so an uninitialised instance answers it.
    private static readonly IReadOnlyList<(Type Seed, int Order)> Seeds =
    [
        .. typeof(IDemoSeed)
            .Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false })
            .Where(t => typeof(IDemoSeed).IsAssignableFrom(t))
            .Select(t => (t, ((IDemoSeed)RuntimeHelpers.GetUninitializedObject(t)).Order)),
    ];

    [Fact]
    [Trait("Req", "API-41")]
    public void Every_seed_has_its_own_recorded_order()
    {
        Assert.Equal(Recorded.Count, Recorded.Distinct().Count());
        Assert.Equal(Recorded.Order(), Seeds.Select(s => s.Order).Order());
    }

    [Fact]
    [Trait("Req", "API-41")]
    public void Structure_comes_before_people_and_people_before_their_records()
    {
        // The activity seed reads every other seed's rows, so it runs last.
        Assert.Equal(DemoSeedOrder.Organization, Recorded.Min());
        Assert.Equal(DemoSeedOrder.People, Recorded.Order().ElementAt(1));
        Assert.Equal(DemoSeedOrder.Activity, Recorded.Max());
    }
}
