namespace Tenure.Api.Tests.Support;

/// <summary>
/// A module's part of the type map of the two-organization sweep (04-security.md ISO-18 step 8,
/// TEST-26), in <c>tests/Features/&lt;Module&gt;/SweepMap.cs</c>. <see cref="Routes"/> maps the
/// route up to an id parameter (<c>/api/v1/files</c>) to the entity type of that id;
/// <see cref="Members"/> maps a request member that carries ids (<c>employeeId</c>) to its type.
/// </summary>
public interface ISweepMap
{
    public IReadOnlyDictionary<string, Type> Routes { get; }

    public IReadOnlyDictionary<string, Type> Members { get; }
}

/// <summary>Finds every module's sweep map in the test assembly.</summary>
public static class SweepMaps
{
    public static IReadOnlyList<ISweepMap> All { get; } =
    [
        .. typeof(SweepMaps)
            .Assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false })
            .Where(type => typeof(ISweepMap).IsAssignableFrom(type))
            .OrderBy(type => type.FullName, StringComparer.Ordinal)
            .Select(type => (ISweepMap)Activator.CreateInstance(type)!),
    ];
}
