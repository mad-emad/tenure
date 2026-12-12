using Tenure.Api.Features.Announcements;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Tests.Features.Announcements;

[Trait("Kind", "Unit")]
public sealed class AnnouncementsRulesTests
{
    private static readonly Guid Author = Guid.CreateVersion7();
    private static readonly Guid Reader = Guid.CreateVersion7();
    private static readonly Guid CompanyA = Guid.CreateVersion7();
    private static readonly Guid CompanyB = Guid.CreateVersion7();
    private static readonly Guid DeptSales = Guid.CreateVersion7();
    private static readonly Guid DeptSupport = Guid.CreateVersion7();

    [Fact]
    [Trait("Req", "ANN-03")]
    public void Audience_list_must_be_empty_for_everyone_and_non_empty_otherwise()
    {
        Assert.True(AnnouncementsRules.IsValidAudience(AudienceScope.Everyone, []));
        Assert.False(AnnouncementsRules.IsValidAudience(AudienceScope.Everyone, [CompanyA]));
        Assert.False(AnnouncementsRules.IsValidAudience(AudienceScope.Company, []));
        Assert.True(AnnouncementsRules.IsValidAudience(AudienceScope.Company, [CompanyA]));
        Assert.False(AnnouncementsRules.IsValidAudience(AudienceScope.Department, []));
        Assert.True(AnnouncementsRules.IsValidAudience(AudienceScope.Department, [DeptSales]));
        Assert.False(AnnouncementsRules.IsValidAudience(AudienceScope.Employees, []));
        Assert.True(AnnouncementsRules.IsValidAudience(AudienceScope.Employees, [Reader]));
    }

    [Theory]
    [InlineData(AudienceScope.Everyone, true)]
    [InlineData(AudienceScope.Company, true)]
    [InlineData(AudienceScope.Department, true)]
    [InlineData(AudienceScope.Employees, true)]
    [Trait("Req", "ANN-04")]
    public void Live_audience_includes_matching_readers_and_excludes_others(
        AudienceScope scope,
        bool expectedForMatch
    )
    {
        Guid[] matching = scope switch
        {
            AudienceScope.Everyone => [],
            AudienceScope.Company => [CompanyA],
            AudienceScope.Department => [DeptSales],
            _ => [Reader],
        };
        Assert.Equal(
            expectedForMatch,
            AnnouncementsRules.CanSee(scope, matching, Author, Reader, CompanyA, DeptSales, false)
        );
        if (scope != AudienceScope.Everyone)
        {
            Assert.False(
                AnnouncementsRules.CanSee(
                    scope,
                    matching,
                    Author,
                    Guid.CreateVersion7(),
                    CompanyB,
                    DeptSupport,
                    readerIsAdmin: false
                )
            );
        }
    }

    [Fact]
    [Trait("Req", "ANN-04")]
    public void Author_and_every_admin_always_see_scoped_announcements()
    {
        Assert.True(
            AnnouncementsRules.CanSee(
                AudienceScope.Department,
                [DeptSales],
                Author,
                Author,
                CompanyB,
                DeptSupport,
                readerIsAdmin: false
            )
        );
        Assert.True(
            AnnouncementsRules.CanSee(
                AudienceScope.Department,
                [DeptSales],
                Author,
                Reader,
                CompanyB,
                DeptSupport,
                readerIsAdmin: true
            )
        );
    }

    [Fact]
    [Trait("Req", "ANN-07")]
    public void Only_author_edits_and_author_or_admin_deletes()
    {
        Assert.True(AnnouncementsRules.CanEdit(Author, Author));
        Assert.False(AnnouncementsRules.CanEdit(Author, Reader));
        Assert.True(AnnouncementsRules.CanDelete(Author, Author, callerIsAdmin: false));
        Assert.True(AnnouncementsRules.CanDelete(Author, Reader, callerIsAdmin: true));
        Assert.False(AnnouncementsRules.CanDelete(Author, Reader, callerIsAdmin: false));
    }

    [Fact]
    [Trait("Req", "ANN-11")]
    public void Reply_must_target_top_level_comment_of_same_announcement()
    {
        var postA = Guid.CreateVersion7();
        var postB = Guid.CreateVersion7();
        var topLevel = Guid.CreateVersion7();

        Assert.True(AnnouncementsRules.IsValidReplyParent(postA, postA, null));
        Assert.False(AnnouncementsRules.IsValidReplyParent(postA, postA, topLevel));
        Assert.False(AnnouncementsRules.IsValidReplyParent(postA, postB, null));
    }

    [Theory]
    [Trait("Req", "ANN-14")]
    [InlineData(0, 20, 1)]
    [InlineData(19, 20, 1)]
    [InlineData(20, 20, 2)]
    [InlineData(45, 20, 3)]
    public void A_position_falls_on_its_page(int position, int pageSize, int page) =>
        Assert.Equal(page, AnnouncementsRules.PageOf(position, pageSize));

    [Fact]
    [Trait("Req", "ACT-07")]
    public void A_comment_is_labelled_with_its_announcement() =>
        Assert.Equal(
            "Comment on All-hands recap",
            AnnouncementsRules.CommentActivityLabel("All-hands recap")
        );
}
