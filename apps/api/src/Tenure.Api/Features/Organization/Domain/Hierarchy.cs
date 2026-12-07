namespace Tenure.Api.Features.Organization.Domain;

/// <summary>
/// The one cycle check of the parent company (ORG-11) and the reporting line (ORG-31). It sits
/// in <c>Domain</c> so that the People module, which owns the reporting manager, can call it too.
/// </summary>
public static class Hierarchy
{
    /// <summary>
    /// True when making <paramref name="proposedParent"/> the parent of <paramref name="self"/>
    /// would close a loop: the record itself, or a walk up from the proposed parent that reaches
    /// it. The walk takes at most as many steps as there are rows, so a corrupt chain that loops
    /// elsewhere cannot run forever; such a chain is refused as well.
    /// </summary>
    public static bool WouldCycle(
        Guid self,
        Guid? proposedParent,
        IReadOnlyDictionary<Guid, Guid?> parentOf
    )
    {
        var current = proposedParent;
        for (var steps = 0; current is { } id; steps++)
        {
            if (id == self || steps > parentOf.Count)
            {
                return true;
            }

            current = parentOf.GetValueOrDefault(id);
        }

        return false;
    }
}
