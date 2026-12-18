using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.People.Domain;
using OrganizationRow = Tenure.Api.Features.Organization.Domain.Organization;

namespace Tenure.Api.Features.People;

/// <summary>
/// The People module's part of the demo story (09-demo.md §5.2, SEED-04, SEED-05, SEED-11): the
/// 56 people of Northstar Labs with their accounts, numbers <c>NSL-1001</c> to <c>NSL-1056</c>,
/// reporting tree, picture (SEED-13) and pay structure with the roster's basic salary, in the
/// Organization seed's two companies. Each person is registered as
/// <c>employee:&lt;roster number&gt;</c> for the later seeds; their shifts come from the Attendance
/// seed, which runs after this one.
/// </summary>
public sealed class PeopleDemoSeed(AppDbContext db, TimeProvider clock) : IDemoSeed
{
    public const string Prefix = "NSL-";

    /// <summary>
    /// People come after the structure and before their records (API-41). The Demo module records
    /// this value in <c>DemoSeedOrder.cs</c>.
    /// </summary>
    public int Order => Demo.DemoSeedOrder.People;

    public async Task SeedAsync(DemoSeedContext context, CancellationToken ct)
    {
        var today = context.Today;
        var calendar = new DemoCalendar(today);
        var now = clock.GetUtcNow();
        var companies = (context.Get("company:inc"), context.Get("company:intl"));
        var ids = new Dictionary<int, Guid>();
        foreach (var person in DemoRoster.People)
        {
            ids[person.Number] = person.Number switch
            {
                2 => context.HrAdminId,
                14 => context.TeamLeadId,
                15 => context.ContributorId,
                _ => Guid.CreateVersion7(),
            };
        }

        foreach (var person in DemoRoster.People)
        {
            var id = ids[person.Number];
            var joined = DemoRoster.JoiningDate(person, calendar);
            var employee = NewEmployee(person, id, joined, companies, context, ids);
            EndIfLeaving(employee, person, calendar);

            var admin = person.Number is 1 or 2;
            var account = new Account(
                id,
                DemoRoster.Email(person),
                admin ? AccountKind.Admin : AccountKind.Employee,
                admin
            );
            if (person.Number != DemoRoster.InvitedNumber)
            {
                account.Activate(now.AddDays(Math.Min(0, joined.DayNumber - today.DayNumber)));
            }

            if (DemoRoster.SuspendedNumbers.Contains(person.Number))
            {
                account.SuspendAccess(now.AddDays(-2));
            }

            var pay = new PayStructure(id);
            pay.SetBasicSalary(person.BasicSalary);
            db.AddRange(employee, account, pay, Picture(person, id));
            context.Register($"employee:{person.Number}", id);
        }

        var organization = await db.Set<OrganizationRow>()
            .SingleAsync(o => o.Id == context.OrganizationId, ct);
        organization.UseDemoNumbering(Prefix, 1000 + DemoRoster.People.Count + 1);
        SeedComments(context, ids);
    }

    // SEED-13: each person's picture is the built-in sample `person-NN.jpg`, NN the roster number.
    private static StoredFile Picture(DemoPerson person, Guid id)
    {
        var name = DemoRoster.PictureFile(person);
        var sample = SampleFiles.Find(DiskFileStore.SamplePrefix + name)
            ?? throw new InvalidOperationException($"Missing sample {name}.");
        return StoredFile.Sample(FileOwnerKind.EmployeePicture, id, sample);
    }

    // The three comments of 09-demo.md §5.12: two on #47's profile by #2, one on INTL by #1.
    private void SeedComments(DemoSeedContext context, Dictionary<int, Guid> ids) =>
        db.AddRange(
            Comment.OnEmployee(
                ids[47],
                ids[2],
                "Exit interview booked for the day before his last day."
            ),
            Comment.OnEmployee(ids[47], ids[2], "Laptop to be returned on the last day."),
            Comment.OnCompany(
                context.Get("company:intl"),
                ids[1],
                "Second support desk opened this month."
            )
        );

    private static Employee NewEmployee(
        DemoPerson person,
        Guid id,
        DateOnly joined,
        (Guid Inc, Guid Intl) companies,
        DemoSeedContext context,
        Dictionary<int, Guid> ids
    )
    {
        var employee = new Employee(
            id,
            PeopleRules.DemoNumber(Prefix, person.Number),
            person.Name,
            person.IsInc ? companies.Inc : companies.Intl,
            joined
        );
        employee.ChangeEmployment(
            person.IsInc ? companies.Inc : companies.Intl,
            person.JobTitle,
            joined,
            WorkType.Permanent,
            TimeType.FullTime,
            NoticePeriod.None,
            person.IsInc ? "Head office" : "International office"
        );
        employee.AssignDepartment(
            person.Department is { } key ? context.Get($"department:{key}") : null
        );
        employee.ReportTo(person.Manager is { } m ? ids[m] : null);
        employee.ChangePersonalDetails(null, DemoRoster.BirthDate(person, context.Today), "", null);
        employee.ChangeContactDetails(DemoRoster.Phone(person), "", "", "", "", "");
        return employee;
    }

    // #47 is in notice period with a last day WD+5; #52 ended at T-35 moved back to a working day.
    private static void EndIfLeaving(Employee employee, DemoPerson person, DemoCalendar calendar)
    {
        if (person.Number == 47)
        {
            employee.EndEmployment(calendar.After(5), EmploymentEndReason.Resigned);
        }
        else if (person.Number == 52)
        {
            employee.EndEmployment(
                calendar.OnOrBefore(calendar.Today.AddDays(-35)),
                EmploymentEndReason.Resigned
            );
        }
    }
}

/// <summary>One roster line of 09-demo.md §5.2.</summary>
public sealed record DemoPerson(
    int Number,
    string Name,
    string JobTitle,
    string? Department,
    string Company,
    int? Manager,
    int JoinedOffset,
    int BornOffset,
    int Age,
    decimal BasicSalary,
    string? EmailName = null
)
{
    public bool IsInc => string.Equals(Company, "INC", StringComparison.Ordinal);
}

/// <summary>The fixed roster and its date and address rules (09-demo.md §5.2, SEED-04, SEED-05).</summary>
public static class DemoRoster
{
    public const int InvitedNumber = 28;

    /// <summary>
    /// Active people whose sign-in is suspended, so that the people list shows more than one
    /// state. None of them leads a team or decides a request of the demo story.
    /// </summary>
    public static readonly IReadOnlySet<int> SuspendedNumbers = new HashSet<int> { 30, 38, 55 };
    public const int AnniversaryNumber = 19;

    private const string Eng = "engineering";
    private const string Pd = "product-and-design";
    private const string Sales = "sales";
    private const string Cs = "customer-support";
    private const string Po = "people-and-operations";
    private const string Fin = "finance";

    public static readonly IReadOnlyList<DemoPerson> People =
    [
        new(
            1,
            "Sofia Lindqvist",
            "Chief Executive Officer",
            null,
            "INC",
            null,
            -2190,
            97,
            46,
            18500
        ),
        new(2, "Amara Okafor", "Head of People", Po, "INC", 1, -1460, -41, 39, 12400),
        new(3, "Hannah Vogel", "People Partner", Po, "INC", 2, -980, 133, 34, 7600),
        new(4, "Isabela Ferreira", "Talent Acquisition Partner", Po, "INC", 2, -610, -77, 31, 6900),
        new(5, "Yusuf Demir", "Office and Operations Manager", Po, "INC", 2, -1720, 58, 44, 6700),
        new(6, "Mia Virtanen", "People Operations Specialist", Po, "INTL", 2, -400, -150, 29, 5600),
        new(7, "Imran Siddiqui", "IT Support Specialist", Po, "INC", 2, -830, 171, 36, 5900),
        new(8, "Hiroshi Yamamoto", "Finance Director", Fin, "INC", 1, -2010, -12, 49, 13200),
        new(9, "Olga Ivanova", "Senior Accountant", Fin, "INC", 8, -1380, 44, 41, 7800),
        new(10, "Kofi Asante", "Compensation Analyst", Fin, "INC", 8, -720, -98, 33, 6900),
        new(11, "Laura Gómez", "Financial Analyst", Fin, "INTL", 8, -505, 121, 30, 6500),
        new(
            12,
            "Benjamin Cohen",
            "Accounts Payable Specialist",
            Fin,
            "INC",
            8,
            -300,
            -166,
            27,
            5400
        ),
        new(13, "Rohan Mehta", "VP of Engineering", Eng, "INC", 1, -1900, 66, 45, 14800),
        new(
            14,
            "Mateo Fernández",
            "Engineering Lead, Platform",
            Eng,
            "INC",
            13,
            -1240,
            -23,
            37,
            10400
        ),
        new(15, "Lina Haddad", "Software Engineer, Platform", Eng, "INC", 14, -690, 35, 29, 7200),
        new(
            16,
            "Diego Romero",
            "Senior Software Engineer, Platform",
            Eng,
            "INC",
            14,
            -1100,
            -130,
            35,
            8900
        ),
        new(17, "Freya Nilsen", "Software Engineer, Platform", Eng, "INTL", 14, -450, 84, 28, 6800),
        new(
            18,
            "Kwame Mensah",
            "Site Reliability Engineer, Platform",
            Eng,
            "INC",
            14,
            -870,
            0,
            32,
            8100
        ),
        new(19, "Aisha Rahman", "Engineering Lead, Web", Eng, "INC", 13, 0, -60, 36, 10100),
        new(20, "Lucas Moreau", "Senior Frontend Engineer", Eng, "INTL", 19, -1300, 150, 38, 8700),
        new(
            21,
            "Mei Lin Chen",
            "Frontend Engineer",
            Eng,
            "INTL",
            19,
            -560,
            -45,
            27,
            6900,
            "meilin.chen"
        ),
        new(22, "Rafael Costa", "Frontend Engineer", Eng, "INC", 19, -780, 102, 31, 7000),
        new(23, "Zeynep Arslan", "Full-Stack Engineer", Eng, "INC", 19, -350, -115, 29, 7100),
        new(24, "Oliver Bennett", "Junior Frontend Engineer", Eng, "INC", 19, -6, 12, 24, 5200),
        new(25, "Tomasz Nowak", "Engineering Lead, Data", Eng, "INC", 13, -1500, 27, 40, 10300),
        new(26, "Ananya Krishnan", "Data Engineer", Eng, "INTL", 25, -640, -70, 30, 7400),
        new(27, "Jonas Weber", "Senior Data Engineer", Eng, "INC", 25, -1150, 160, 39, 8800),
        new(28, "Thandiwe Dlamini", "Data Analyst", Eng, "INC", 25, 0, -88, 26, 6200),
        new(
            29,
            "Nikolai Petrov",
            "Machine Learning Engineer",
            Eng,
            "INTL",
            25,
            -740,
            140,
            34,
            8600
        ),
        new(30, "Yuki Tanaka", "Analytics Engineer", Eng, "INTL", 25, -420, -35, 28, 7000),
        new(31, "Elena Rossi", "Director of Product", Pd, "INC", 1, -1650, 75, 42, 13000),
        new(32, "Sana Qureshi", "Design Lead", Pd, "INC", 31, -1190, -140, 35, 9800),
        new(33, "Leila Farahani", "Product Designer", Pd, "INC", 32, -530, 2, 30, 7000),
        new(34, "Tobias Becker", "Senior Product Designer", Pd, "INTL", 32, -1010, -20, 37, 8300),
        new(35, "Aroha Ngata", "UX Researcher", Pd, "INTL", 32, -470, 112, 31, 6900),
        new(36, "Camille Dubois", "Senior Product Manager", Pd, "INC", 31, -1270, -92, 38, 9600),
        new(37, "Ji-ho Park", "Product Manager", Pd, "INC", 31, -600, 63, 32, 8200),
        new(38, "Daniel Okonkwo", "Product Manager", Pd, "INTL", 31, -380, -155, 33, 8000),
        new(39, "Carlos Mendoza", "VP of Sales", Sales, "INC", 1, -1800, 170, 47, 14200),
        new(
            40,
            "Fatima Zahra El Idrissi",
            "Sales Lead, International",
            Sales,
            "INTL",
            39,
            -1120,
            -8,
            38,
            9700,
            "fatima.elidrissi"
        ),
        new(41, "Ahmed Karim", "Account Executive", Sales, "INTL", 40, -700, 49, 33, 6600),
        new(42, "Eleni Papadopoulos", "Account Executive", Sales, "INTL", 40, -560, -125, 29, 6400),
        new(43, "Bogdan Ionescu", "Account Executive", Sales, "INTL", 40, -900, 90, 35, 6500),
        new(
            44,
            "Nadia Kowalczyk",
            "Sales Development Representative",
            Sales,
            "INTL",
            40,
            -260,
            -62,
            25,
            4900
        ),
        new(45, "Patrick O'Brien", "Sales Lead, Americas", Sales, "INC", 39, -1330, 18, 41, 9900),
        new(46, "Grace Wanjiru", "Account Executive", Sales, "INC", 45, -820, -110, 31, 6600),
        new(47, "Ethan Brooks", "Account Executive", Sales, "INC", 45, -1040, 146, 34, 6700),
        new(
            48,
            "Valentina Ruiz",
            "Sales Development Representative",
            Sales,
            "INC",
            45,
            -330,
            -30,
            26,
            4900
        ),
        new(49, "Maria Santos", "Head of Customer Support", Cs, "INTL", 1, -1580, 4, 43, 11200),
        new(50, "Arjun Nair", "Support Team Lead", Cs, "INTL", 49, -1210, -175, 36, 7900),
        new(51, "Linh Nguyen", "Support Specialist", Cs, "INTL", 50, -640, 88, 29, 5000),
        new(52, "Pedro Alves", "Support Specialist", Cs, "INTL", 50, -980, 125, 32, 5100),
        new(53, "Chloe Martin", "Senior Support Specialist", Cs, "INTL", 50, -1060, -72, 34, 5800),
        new(54, "Omar Farouk", "Support Specialist", Cs, "INTL", 50, -520, 60, 30, 5000),
        new(55, "Ana Tupou", "Support Specialist", Cs, "INTL", 50, -290, -135, 27, 4800),
        new(56, "Kateryna Melnyk", "Support Specialist", Cs, "INTL", 50, -470, 29, 31, 4900),
    ];

    /// <summary>
    /// "Joined" moved back to the previous Friday when it lands on a weekend; #19 joined exactly
    /// three years before T+3; #28 starts on the first working day on or after the next Monday
    /// after T, so a holiday on that Monday moves the start (09-demo.md §5.2).
    /// </summary>
    public static DateOnly JoiningDate(DemoPerson person, DemoCalendar calendar) =>
        person.Number switch
        {
            AnniversaryNumber => calendar.Today.AddDays(3).AddYears(-3),
            InvitedNumber => calendar.OnOrAfter(NextMonday(calendar.Today)),
            _ => PreviousWeekday(calendar.Today.AddDays(person.JoinedOffset)),
        };

    /// <summary>(T + d days) − age years; 29 February becomes 28 February.</summary>
    public static DateOnly BirthDate(DemoPerson person, DateOnly today) =>
        today.AddDays(person.BornOffset).AddYears(-person.Age);

    /// <summary>SEED-04: first.last, lower case, letters folded to ASCII, no apostrophes or spaces.</summary>
    public static string Email(DemoPerson person)
    {
        var parts = person.Name.Split(' ');
        var local = person.EmailName ?? $"{Fold(parts[0])}.{Fold(parts[^1])}";
        return $"{local}@northstarlabs.example";
    }

    /// <summary>SEED-13: <c>person-NN.jpg</c>, NN the roster number padded to two digits.</summary>
    public static string PictureFile(DemoPerson person) =>
        $"person-{person.Number.ToString("00", CultureInfo.InvariantCulture)}.jpg";

    /// <summary>SEED-05: reserved fictional ranges, by company.</summary>
    public static string Phone(DemoPerson person) =>
        person.IsInc
            ? $"+1 202 555 01{person.Number.ToString("00", CultureInfo.InvariantCulture)}"
            : $"+44 7700 900{person.Number.ToString("000", CultureInfo.InvariantCulture)}";

    // The roster's "moved back to the previous Friday when it lands on a weekend".
    private static DateOnly PreviousWeekday(DateOnly date) =>
        date.DayOfWeek switch
        {
            DayOfWeek.Saturday => date.AddDays(-1),
            DayOfWeek.Sunday => date.AddDays(-2),
            _ => date,
        };

    public static DateOnly NextMonday(DateOnly today)
    {
        var days = ((int)DayOfWeek.Monday - (int)today.DayOfWeek + 7) % 7;
        return today.AddDays(days == 0 ? 7 : days);
    }

    private static string Fold(string text)
    {
        var builder = new StringBuilder();
        foreach (var c in text.Normalize(NormalizationForm.FormD))
        {
            if (char.IsAsciiLetterOrDigit(c) || c == '-')
            {
                builder.Append(char.ToLowerInvariant(c));
            }
        }

        return builder.ToString();
    }
}
