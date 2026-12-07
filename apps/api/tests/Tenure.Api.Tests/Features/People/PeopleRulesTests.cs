using System.Globalization;
using Tenure.Api.Features.People;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Tests.Features.People;

/// <summary>The People module's pure rules (02-rules/people.md), with the chapter's worked examples.</summary>
[Trait("Kind", "Unit")]
public sealed class PeopleRulesTests
{
    private static readonly DateOnly Today = new(2027, 3, 10);

    [Fact]
    [Trait("Req", "PPL-13")]
    public void The_counter_follows_the_worked_example()
    {
        // Prefix EMP-, counter 57; one person created (58), one row without a number (59), then
        // an import of EMP-0120, EMP-0099 and LEGACY-7.
        var counter = PeopleRules.CounterAfterImport(
            59,
            "EMP-",
            ["EMP-0120", "EMP-0099", "LEGACY-7", "EMP-0058"]
        );

        Assert.Equal(121, counter);
    }

    [Theory]
    [Trait("Req", "PPL-13")]
    [InlineData(10, "EMP-", new string[0], 10)]
    [InlineData(10, "EMP-", new[] { "EMP-0003" }, 10)]
    [InlineData(10, "EMP-", new[] { "emp-0042 " }, 43)]
    [InlineData(10, "EMP-", new[] { "EMP-" }, 10)]
    [InlineData(10, "EMP-", new[] { "EMP-12A" }, 10)]
    [InlineData(10, "EMP-", new[] { "NS-0500" }, 10)]
    [InlineData(10, "EMP-", new[] { "EMP-99999999999" }, 10)]
    [InlineData(10, "", new[] { "77" }, 78)]
    public void Only_numbers_of_the_current_prefix_and_digits_move_the_counter(
        int counter,
        string prefix,
        string[] numbers,
        int expected
    ) => Assert.Equal(expected, PeopleRules.CounterAfterImport(counter, prefix, numbers));

    [Theory]
    [Trait("Req", "PPL-53")]
    [InlineData("EMP-0001", true)]
    [InlineData("legacy_7", true)]
    [InlineData("12345678901234567890", true)]
    [InlineData("123456789012345678901", false)]
    [InlineData("EMP 1", false)]
    [InlineData("EMP/1", false)]
    [InlineData("", false)]
    public void An_imported_number_is_1_to_20_letters_digits_hyphens_or_underscores(
        string number,
        bool importable
    ) => Assert.Equal(importable, PeopleRules.IsImportableNumber(number));

    [Fact]
    [Trait("Req", "PPL-10")]
    public void Numbers_are_compared_trimmed_and_upper_cased() =>
        Assert.Equal("EMP-0001", PeopleRules.NormalizeNumber("  emp-0001 "));

    [Theory]
    [Trait("Req", "DM-41")]
    [InlineData(null, false, LifecycleState.Invited)]
    [InlineData(null, true, LifecycleState.Active)]
    [InlineData("2027-03-10", true, LifecycleState.Active)]
    [InlineData("2027-03-10", false, LifecycleState.Invited)]
    [InlineData("2027-03-09", true, LifecycleState.Ended)]
    [InlineData("2027-03-09", false, LifecycleState.Ended)]
    [InlineData("2027-04-01", true, LifecycleState.Active)]
    public void The_state_is_derived_from_the_end_date_and_activation(
        string? endDate,
        bool activated,
        LifecycleState expected
    ) =>
        Assert.Equal(
            expected,
            PeopleRules.StateOf(
                endDate is null ? null : DateOnly.Parse(endDate, CultureInfo.InvariantCulture),
                activated,
                Today
            )
        );

    [Theory]
    [Trait("Req", "PPL-49")]
    [InlineData(true, true, false, false, true)]
    [InlineData(false, true, false, false, false)]
    [InlineData(true, false, false, false, false)]
    [InlineData(true, true, true, false, false)]
    [InlineData(true, true, false, true, false)]
    public void An_admin_who_can_act_is_activated_unsuspended_and_has_no_end_date(
        bool isAdmin,
        bool activated,
        bool suspended,
        bool hasEndDate,
        bool expected
    ) =>
        Assert.Equal(
            expected,
            PeopleRules.CanAct(isAdmin, activated, suspended, hasEndDate ? Today.AddDays(30) : null)
        );

    [Fact]
    [Trait("Req", "ORG-31")]
    public void A_manager_whose_chain_reaches_the_person_creates_a_cycle()
    {
        Guid a = Guid.NewGuid(),
            b = Guid.NewGuid(),
            c = Guid.NewGuid(),
            d = Guid.NewGuid();
        // c reports to b, b reports to a.
        var managerOf = new Dictionary<Guid, Guid?>
        {
            [a] = null,
            [b] = a,
            [c] = b,
            [d] = null,
        };

        Assert.True(PeopleRules.CreatesCycle(a, c, managerOf));
        Assert.True(PeopleRules.CreatesCycle(a, a, managerOf));
        Assert.False(PeopleRules.CreatesCycle(c, a, managerOf));
        Assert.False(PeopleRules.CreatesCycle(a, d, managerOf));
    }

    [Fact]
    [Trait("Req", "ORG-31")]
    public void A_corrupt_loop_above_the_person_ends_the_walk()
    {
        Guid a = Guid.NewGuid(),
            b = Guid.NewGuid(),
            c = Guid.NewGuid();
        var managerOf = new Dictionary<Guid, Guid?> { [b] = c, [c] = b };

        Assert.False(PeopleRules.CreatesCycle(a, b, managerOf));
    }

    [Fact]
    [Trait("Req", "PPL-24")]
    public void The_invitation_state_follows_the_latest_open_link()
    {
        var now = new DateTimeOffset(2027, 3, 10, 10, 0, 0, TimeSpan.Zero);

        Assert.Equal(InvitationState.NotInvited, PeopleRules.InvitationStateOf(null, now));
        Assert.Equal(InvitationState.Sent, PeopleRules.InvitationStateOf(now.AddHours(1), now));
        Assert.Equal(InvitationState.Expired, PeopleRules.InvitationStateOf(now, now));
    }

    [Theory]
    [Trait("Req", "PPL-52")]
    [InlineData("Full time", TimeType.FullTime)]
    [InlineData("full-time", TimeType.FullTime)]
    [InlineData("FULL_TIME", TimeType.FullTime)]
    [InlineData("parttime", TimeType.PartTime)]
    public void Enum_columns_accept_labels_ignoring_case_and_separators(
        string text,
        TimeType expected
    )
    {
        Assert.True(PeopleRules.TryParseLabel<TimeType>(text, out var value));
        Assert.Equal(expected, value);
    }

    [Fact]
    [Trait("Req", "PPL-52")]
    public void An_unknown_label_is_refused() =>
        Assert.False(PeopleRules.TryParseLabel<TimeType>("Sometimes", out _));

    [Theory]
    [Trait("Req", "PPL-02")]
    [InlineData(null, true)]
    [InlineData("1900-01-01", true)]
    [InlineData("1899-12-31", false)]
    [InlineData("2027-03-10", true)]
    [InlineData("2027-03-11", false)]
    public void A_date_of_birth_lies_from_1900_to_today(string? dateOfBirth, bool valid) =>
        Assert.Equal(
            valid,
            PeopleRules.IsValidDateOfBirth(
                dateOfBirth is null
                    ? null
                    : DateOnly.Parse(dateOfBirth, CultureInfo.InvariantCulture),
                Today
            )
        );

    [Fact]
    [Trait("Req", "X-83")]
    public void Mentions_are_the_distinct_ids_of_the_tokens_in_order()
    {
        Guid first = Guid.NewGuid(),
            second = Guid.NewGuid();

        var ids = PeopleRules.MentionedIds(
            $"Ask @[{first}] and @[{second}], then @[{first}] again; @[not-an-id] and @{second} are text."
        );

        Assert.Equal([first, second], ids);
    }

    [Theory]
    [Trait("Req", "SEED-01")]
    [InlineData("NSL-", 1, "NSL-1001")]
    [InlineData("NSL-", 56, "NSL-1056")]
    public void A_demo_number_is_the_prefix_and_1000_plus_the_roster_number(
        string prefix,
        int roster,
        string expected
    ) => Assert.Equal(expected, PeopleRules.DemoNumber(prefix, roster));
}
