namespace Tenure.Api.Common.Errors;

public static class EntityReferences
{
    /// <summary>The kinds with a non-zero count, in the order given.</summary>
    public static IReadOnlyList<EntityReference> Of(
        params (string EntityType, int Count)[] counts
    ) =>
        [.. counts.Where(c => c.Count > 0).Select(c => new EntityReference(c.EntityType, c.Count))];
}
