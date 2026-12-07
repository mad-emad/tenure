using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Tests.Features.Organization;

/// <summary>
/// The one cycle check of companies and the reporting line (02-rules/organization.md ORG-11,
/// ORG-31), with the chapter's worked example.
/// </summary>
[Trait("Kind", "Unit")]
public sealed class HierarchyTests
{
    private static readonly Guid Ana = Guid.Parse("00000000-0000-0000-0000-00000000000a");
    private static readonly Guid Ben = Guid.Parse("00000000-0000-0000-0000-00000000000b");
    private static readonly Guid Chen = Guid.Parse("00000000-0000-0000-0000-00000000000c");
    private static readonly Guid Dara = Guid.Parse("00000000-0000-0000-0000-00000000000d");

    // Ana (no manager), Ben (manager Ana), Chen (manager Ben), Dara (no manager).
    private static readonly Dictionary<Guid, Guid?> Line = new()
    {
        [Ana] = null,
        [Ben] = Ana,
        [Chen] = Ben,
        [Dara] = null,
    };

    public static TheoryData<string, Guid, Guid?, bool> Cases =>
        new()
        {
            { "Ana under Chen closes Chen → Ben → Ana", Ana, Chen, true },
            { "Ana under Dara: Dara → (none)", Ana, Dara, false },
            { "a record cannot be its own parent", Ben, Ben, true },
            { "no parent is never a cycle", Ana, null, false },
            { "Chen under Ana keeps the tree", Chen, Ana, false },
            { "Ben under Chen, his own report", Ben, Chen, true },
            { "a parent not in the map ends the walk", Ana, Guid.Empty, false },
        };

    [Theory]
    [Trait("Req", "ORG-11")]
    [Trait("Req", "ORG-31")]
    [MemberData(nameof(Cases))]
    public void Would_cycle(string because, Guid self, Guid? parent, bool expected) =>
        Assert.True(expected == Hierarchy.WouldCycle(self, parent, Line), because);

    [Fact]
    [Trait("Req", "ORG-11")]
    public void A_corrupt_chain_that_loops_elsewhere_stops_and_is_refused()
    {
        var x = Guid.CreateVersion7();
        var y = Guid.CreateVersion7();
        // x and y name each other; the walk from x never reaches Dara but must still end.
        var corrupt = new Dictionary<Guid, Guid?>
        {
            [x] = y,
            [y] = x,
            [Dara] = null,
        };

        Assert.True(Hierarchy.WouldCycle(Dara, x, corrupt));
    }
}
