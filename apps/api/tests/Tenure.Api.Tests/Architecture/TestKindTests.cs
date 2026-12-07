using System.Reflection;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// Every test class carries one <c>Kind</c> trait, so a run filtered by kind skips nothing
/// (07-testing.md TEST-08).
/// </summary>
[Trait("Kind", "Unit")]
public sealed class TestKindTests
{
    [Fact]
    [Trait("Req", "TEST-08")]
    public void Every_test_class_is_unit_or_integration_and_a_shared_host_means_integration()
    {
        var violations = typeof(TestKindTests)
            .Assembly.GetTypes()
            .Where(IsTestClass)
            .Select(type => (type, kinds: Kinds(type)))
            .Where(c =>
                c.kinds is not ["Unit"] and not ["Integration"]
                || (UsesSharedHost(c.type) && c.kinds is not ["Integration"])
            )
            .Select(c => $"{c.type.Name}: [{string.Join(", ", c.kinds)}]");

        Assert.Empty(violations);
    }

    private static bool IsTestClass(Type type) =>
        type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Any(m => m.IsDefined(typeof(FactAttribute), inherit: true));

    private static string[] Kinds(Type type) =>
        [
            .. type.GetCustomAttributesData()
                .Where(a => a.AttributeType == typeof(TraitAttribute))
                .Where(a => Equals(a.ConstructorArguments[0].Value, "Kind"))
                .Select(a => (string)a.ConstructorArguments[1].Value!),
        ];

    private static bool UsesSharedHost(Type type) =>
        type.GetConstructors()
            .SelectMany(c => c.GetParameters())
            .Any(p => p.ParameterType == typeof(TestHost));
}
