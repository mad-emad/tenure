using System.Globalization;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Announcements.Domain;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Announcements;

/// <summary>
/// The Announcements module's part of the demo story (09-demo.md §5.13): eight announcements
/// (A1–A8) across Everyone, the International company and the Product and Design department,
/// with comments, one reply, mentions and likes from people inside each audience.
/// </summary>
public sealed class AnnouncementsDemoSeed(AppDbContext db, OrgClock clock) : IDemoSeed
{
    /// <summary>After people, structure and operational records; before notifications (API-41).</summary>
    public int Order => Demo.DemoSeedOrder.Announcements;

    private static readonly int[] EveryoneLikers =
    [
        1,
        2,
        3,
        4,
        5,
        6,
        7,
        8,
        9,
        10,
        11,
        13,
        14,
        15,
        16,
        17,
        18,
        19,
        20,
        21,
        22,
    ];

    // Active people employed by Northstar Labs International Ltd. (09-demo.md §5.2; excludes #52 Ended).
    private static readonly int[] IntlLikers =
    [
        6,
        11,
        17,
        20,
        21,
        26,
        29,
        30,
        34,
        35,
        38,
        40,
        41,
        42,
        43,
        44,
        49,
        50,
        51,
        53,
        54,
    ];

    // Active people in Product and Design (09-demo.md §5.2).
    private static readonly int[] ProductLikers = [31, 32, 33, 36];

    public async Task SeedAsync(DemoSeedContext context, CancellationToken ct)
    {
        var run = new Run(db, clock, context);
        run.SeedA1();
        run.SeedA2();
        run.SeedA3();
        run.SeedA4();
        run.SeedA5();
        run.SeedA6();
        run.SeedA7();
        run.SeedA8();
        await run.SaveAndBackdateAsync(ct);
    }

    private sealed class Run(AppDbContext db, OrgClock clock, DemoSeedContext context)
    {
        private readonly DemoCalendar _calendar = new(context.Today);
        private readonly DateTimeOffset _now = clock.Now;
        private readonly List<(Announcement Post, DateTimeOffset PostedAt)> _posts = [];
        private readonly List<(AnnouncementComment Comment, DateTimeOffset PostedAt)> _comments =
        [];

        public void SeedA1()
        {
            var communityLabel = DemoCalendar
                .HolidayDate(context.Today, 4)
                .ToString("MMM d, yyyy", CultureInfo.InvariantCulture);

            // A1: P - 2 h, by #2 Amara, Everyone, 2 comments, 9 likes.
            var a1Time = _now.AddHours(-2);
            var a1 = AddPost(
                "a1",
                2,
                $"Community Day on {communityLabel}: the office is closed",
                "Both offices are closed for Community Day. Take the day off to rest or volunteer with your local community. Support rotations are covered by the holiday schedule.",
                AudienceScope.Everyone,
                [],
                a1Time,
                EveryoneLikers,
                9
            );
            AddComment(a1, a1Time, 14, "Looking forward to a quiet Friday.", 20);
            AddComment(a1, a1Time, 31, "Thanks for the reminder, Amara!", 45);
        }

        public void SeedA2()
        {
            // A2: WD-1 10:00, by #1 Sofia, Everyone, mentions #24 Oliver, 6 comments incl. 1 reply, 14 likes.
            var a2Time = At(_calendar.Before(1), 10, 0);
            var a2 = AddPost(
                "a2",
                1,
                "Welcome Oliver Bennett to the Web team",
                $"Please join me in welcoming @[{Person(24)}] as Junior Frontend Engineer on Aisha's Web team. He starts this week from the head office.",
                AudienceScope.Everyone,
                [],
                a2Time,
                EveryoneLikers,
                14,
                mentionedPeople: [24]
            );
            var first = AddComment(a2, a2Time, 19, "Excited to have you on the team, Oliver!", 15);
            AddComment(
                a2,
                a2Time,
                24,
                "Thank you all! Great to be here and meeting everyone.",
                30,
                parentId: first.Id
            );
            AddComment(
                a2,
                a2Time,
                20,
                "Welcome aboard! Ping me if you need anything with the UI kit.",
                45
            );
            AddComment(a2, a2Time, 15, "Welcome to Northstar, Oliver!", 60);
            AddComment(
                a2,
                a2Time,
                32,
                "Welcome! Looking forward to working together on the design system.",
                80
            );
            AddComment(
                a2,
                a2Time,
                3,
                "Let me know if you need anything during your first week.",
                100
            );
        }

        public void SeedA3()
        {
            // A3: WD-3 11:30, by #2 Amara, Everyone, 3 comments, 7 likes.
            var a3Time = At(_calendar.Before(3), 11, 30);
            var a3 = AddPost(
                "a3",
                2,
                "Wellness stipend: how to claim it",
                "Every employee can claim eligible wellness expenses through the Expenses module. Attach your receipt and pick the category that fits best.",
                AudienceScope.Everyone,
                [],
                a3Time,
                EveryoneLikers,
                7
            );
            AddComment(a3, a3Time, 16, "Does this include climbing gym passes?", 25);
            AddComment(a3, a3Time, 2, "Yes, gym and fitness memberships are covered.", 45);
            AddComment(a3, a3Time, 29, "Super clear, thanks!", 70);
        }

        public void SeedA4()
        {
            // A4: WD-6 16:00, by #1 Sofia, Everyone, 4 comments (#14 mentions #15 Lina), 18 likes.
            var a4Time = At(_calendar.Before(6), 16, 0);
            var a4 = AddPost(
                "a4",
                1,
                "All-hands recap",
                "Thanks everyone for joining this month's all-hands. Highlights: zero-downtime database migration shipped smoothly, International support desk is live, and Q2 roadmap is in review.",
                AudienceScope.Everyone,
                [],
                a4Time,
                EveryoneLikers,
                18
            );
            AddComment(
                a4,
                a4Time,
                14,
                $"Shout-out to @[{Person(15)}] for the zero-downtime migration.",
                20,
                mentionedPeople: [15],
                registerKey: "announcement-comment:a4-lina-mention"
            );
            AddComment(
                a4,
                a4Time,
                15,
                "Appreciate it, Mateo — huge team effort on testing too!",
                45
            );
            AddComment(
                a4,
                a4Time,
                13,
                "Really proud of how calmly Platform handled the cutover.",
                70
            );
            AddComment(
                a4,
                a4Time,
                8,
                "Slides are in the Handbooks folder if anyone missed the call.",
                95
            );
        }

        public void SeedA5()
        {
            // A5: WD-10 09:15, by #2 Amara, Everyone, 2 comments, 6 likes.
            var a5Time = At(_calendar.Before(10), 9, 15);
            var a5 = AddPost(
                "a5",
                2,
                "Leave policy update: carry forward up to 5 days",
                "Annual leave continues to grant 20 days per calendar year, and up to 5 unused days now carry forward into the next leave year.",
                AudienceScope.Everyone,
                [],
                a5Time,
                EveryoneLikers,
                6
            );
            AddComment(a5, a5Time, 10, "Helpful to know ahead of summer planning.", 35);
            AddComment(a5, a5Time, 45, "Thanks for keeping this simple and transparent.", 65);
        }

        public void SeedA6()
        {
            // A6: WD-15 12:00, by #1 Sofia, Company INTL only, 5 comments, 21 likes (all INTL).
            var a6Time = At(_calendar.Before(15), 12, 0);
            var a6 = AddPost(
                "a6",
                1,
                "Northstar Labs International opens a second support desk",
                "Our London office now runs a second support desk covering late-shift hours for international customers. Thank you to Maria and Arjun for getting it up and running.",
                AudienceScope.Company,
                [context.Get("company:intl")],
                a6Time,
                IntlLikers,
                21
            );
            AddComment(
                a6,
                a6Time,
                49,
                "Huge milestone for the team — first week has gone smoothly!",
                20
            );
            AddComment(a6, a6Time, 50, "Response times already dropped by a third.", 40);
            AddComment(a6, a6Time, 51, "Love the quieter handoffs between shifts.", 60);
            AddComment(
                a6,
                a6Time,
                40,
                "Customers in Europe noticed the difference right away.",
                85
            );
            AddComment(a6, a6Time, 6, "Great work everyone in London!", 110);
        }

        public void SeedA7()
        {
            // A7: Founders' Day + 1 working day, 09:30, by #2 Amara, Everyone, 3 comments, 15 likes.
            var foundersNext = _calendar.OnOrAfter(
                DemoCalendar.HolidayDate(context.Today, -24).AddDays(1)
            );
            var a7Time = At(foundersNext, 9, 30);
            var a7 = AddPost(
                "a7",
                2,
                "Thank you to the support team who worked on Founders' Day",
                "A big thank you to Linh, Chloe and Omar for keeping customer support running on Founders' Day while the rest of us were out.",
                AudienceScope.Everyone,
                [],
                a7Time,
                EveryoneLikers,
                15
            );
            AddComment(a7, a7Time, 51, "Happy to help — it was a quiet queue!", 25);
            AddComment(a7, a7Time, 53, "Thanks Amara!", 45);
            AddComment(a7, a7Time, 54, "Appreciate the shout-out.", 70);
        }

        public void SeedA8()
        {
            // A8: WD-35 14:00, by #1 Sofia, Department Product and Design only, 1 comment, 4 likes.
            var a8Time = At(_calendar.Before(35), 14, 0);
            var a8 = AddPost(
                "a8",
                1,
                "Planning week dates",
                "Product and Design planning week starts on the first Monday of next month. Please add your discovery notes before Friday afternoon.",
                AudienceScope.Department,
                [context.Get("department:product-and-design")],
                a8Time,
                ProductLikers,
                4
            );
            AddComment(a8, a8Time, 32, "Design crit slots are on the calendar.", 30);
        }

        public async Task SaveAndBackdateAsync(CancellationToken ct)
        {
            await db.SaveChangesAsync(ct);

            // Backdate CreatedAt after insert (SEED-06, X-06); UpdatedBy stays null so seeded posts do not show "Edited".
            foreach (var (post, postedAt) in _posts)
            {
                db.Entry(post).Property(p => p.CreatedAt).CurrentValue = postedAt;
            }

            foreach (var (comment, postedAt) in _comments)
            {
                db.Entry(comment).Property(c => c.CreatedAt).CurrentValue = postedAt;
            }

            await db.SaveChangesAsync(ct);
        }

        private DateTimeOffset Clamp(DateTimeOffset value) =>
            value <= _now ? value : _now.AddMinutes(-1);

        private DateTimeOffset At(DateOnly date, int hour, int minute) =>
            Clamp(clock.ToInstant(date, new TimeOnly(hour, minute)));

        private Guid Person(int number) => context.Get($"employee:{number}");

        private Announcement AddPost(
            string key,
            int author,
            string title,
            string body,
            AudienceScope scope,
            Guid[] audienceIds,
            DateTimeOffset postedAt,
            int[] likers,
            int likeCount,
            int[]? mentionedPeople = null
        )
        {
            var post = new Announcement(Person(author), title, body, scope, audienceIds);
            db.Add(post);
            context.Register($"announcement:{key}", post.Id);
            _posts.Add((post, postedAt));

            foreach (var mentioned in mentionedPeople ?? [])
            {
                db.Add(new AnnouncementMention(post.Id, Person(mentioned), postedAt));
            }

            for (var i = 0; i < likeCount; i++)
            {
                db.Add(
                    new AnnouncementLike(
                        post.Id,
                        Person(likers[i]),
                        Clamp(postedAt.AddMinutes(5 + i * 3))
                    )
                );
            }

            return post;
        }

        private AnnouncementComment AddComment(
            Announcement post,
            DateTimeOffset postTime,
            int author,
            string body,
            int minutesAfter,
            Guid? parentId = null,
            int[]? mentionedPeople = null,
            string? registerKey = null
        )
        {
            var commentTime = Clamp(postTime.AddMinutes(minutesAfter));
            var comment = new AnnouncementComment(post.Id, parentId, Person(author), body);
            db.Add(comment);
            _comments.Add((comment, commentTime));
            if (registerKey is not null)
            {
                context.Register(registerKey, comment.Id);
            }

            foreach (var mentioned in mentionedPeople ?? [])
            {
                db.Add(new AnnouncementCommentMention(comment.Id, Person(mentioned), commentTime));
            }

            return comment;
        }
    }
}
