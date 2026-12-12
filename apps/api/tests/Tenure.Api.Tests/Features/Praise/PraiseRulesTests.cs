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

    [Theory]
    [Trait("Req", "PRS-02")]
    [InlineData(PraiseBadge.TopPerformer, "Top Performer")]
    [InlineData(PraiseBadge.LeadershipImpact, "Leadership Impact")]
    [InlineData(PraiseBadge.CustomerHero, "Customer Hero")]
    [InlineData(PraiseBadge.AboveAndBeyond, "Above & Beyond")]
    [InlineData(PraiseBadge.HighFive, "High Five")]
    [InlineData(PraiseBadge.LeavingALegacy, "Leaving a Legacy")]
    [InlineData(PraiseBadge.TeamPlayer, "Team Player")]
    [InlineData(PraiseBadge.RockstarRookie, "Rockstar Rookie")]
    [InlineData(PraiseBadge.RisingStar, "Rising Star")]
    public void Each_badge_has_its_chapter_label(PraiseBadge badge, string label) =>
        Assert.Equal(label, PraiseRules.BadgeLabel(badge));

    [Fact]
    [Trait("Req", "ACT-07")]
    public void The_activity_label_names_the_badge_and_the_recipient() =>
        Assert.Equal(
            "Above & Beyond for Lina Haddad",
            PraiseRules.ActivityLabel(PraiseBadge.AboveAndBeyond, "Lina Haddad")
        );
}
