using Tenure.Api.Features.Praise;
using Tenure.Api.Features.Praise.Domain;

namespace Tenure.Api.Tests.Features.Praise;

[Trait("Kind", "Unit")]
public sealed class PraiseRulesTests
{
    [Fact]
    [Trait("Req", "PRS-01")]
    public void Self_praise_is_detected()
    {
        var id = Guid.CreateVersion7();
        Assert.True(PraiseRules.IsSelf(id, id));
        Assert.False(PraiseRules.IsSelf(id, Guid.CreateVersion7()));
    }

    [Fact]
    [Trait("Req", "PRS-02")]
    public void Nine_named_badges_exist() => Assert.Equal(9, Enum.GetValues<PraiseBadge>().Length);

    [Fact]
    [Trait("Req", "PRS-04")]
    public void Only_giver_or_admin_can_delete()
    {
        var giver = Guid.CreateVersion7();
        var recipient = Guid.CreateVersion7();
        Assert.True(PraiseRules.CanDelete(giver, giver, callerIsAdmin: false));
        Assert.True(PraiseRules.CanDelete(giver, recipient, callerIsAdmin: true));
        Assert.False(PraiseRules.CanDelete(giver, recipient, callerIsAdmin: false));
    }
}
