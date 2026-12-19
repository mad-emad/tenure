using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Documents.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Documents;

/// <summary>The roster's contracts, identity records and qualifications (SEED-50, SEED-51).</summary>
public sealed class DocumentsDemoSeed(AppDbContext db, OrgClock clock) : IDemoSeed
{
    public int Order => Demo.DemoSeedOrder.Documents;

    private sealed record Types(
        DocumentType Contract,
        DocumentType Passport,
        DocumentType Degree,
        DocumentType Card,
        DocumentTypeField Number,
        DocumentTypeField Country
    );

    private sealed record Upload(EmployeeDocument Document, DateOnly Submitted);

    public async Task SeedAsync(DemoSeedContext context, CancellationToken ct)
    {
        var calendar = new DemoCalendar(context.Today);
        var types = CreateTypes();
        SeedOrganizationDocuments();
        var people = await db.Set<Employee>()
            .AsNoTracking()
            .ToDictionaryAsync(p => p.Id, p => p.JoiningDate, ct);
        var uploads = new List<Upload>();
        for (var number = 1; number <= 56; number++)
        {
            // Roster numbers with no person (09-demo.md §5.2) are skipped, like #28 and #52.
            if (number is 28 or 52 || !TryPerson(context, number, out var person))
                continue;
            var decider = number == 2 ? context.Get("employee:1") : context.Get("employee:2");
            var joined = people[person];
            var contract = Add(person, types.Contract, null, "contract.pdf", joined, uploads);
            if (number != 24)
            {
                var first = calendar.OnOrAfter(joined.AddDays(1));
                contract.Verify(decider, At(calendar.OnOrAfter(first.AddDays(1))));
            }
            if (number is <= 27 or >= 29 and <= 39 or 41 or 47)
                SeedPassport(types, number, person, decider, joined, calendar, uploads);
            SeedAdditionalRecords(types, number, person, decider, calendar, uploads);
        }
        await db.SaveChangesAsync(ct);
        foreach (var upload in uploads)
        {
            db.Entry(upload.Document).Property(d => d.CreatedAt).CurrentValue = clock.ToInstant(
                upload.Submitted,
                new TimeOnly(9, 0)
            );
        }
        await db.SaveChangesAsync(ct);
    }

    private void SeedAdditionalRecords(
        Types types,
        int number,
        Guid person,
        Guid decider,
        DemoCalendar calendar,
        List<Upload> uploads
    )
    {
        if (number is 9 or 13 or 15 or 16 or 25 or 27 or 31 or 32 or 36 or 39 or 40 or 50)
        {
            var degree = Add(
                person,
                types.Degree,
                null,
                "certificate.pdf",
                calendar.Before(8),
                uploads
            );
            if (number == 15)
                degree.Reject(
                    decider,
                    At(calendar.Before(6)),
                    "The scan is cut off at the bottom. Please upload the full page."
                );
            else
                degree.Verify(decider, At(calendar.Before(6)));
        }
        if (number is 14 or 53)
        {
            var card = Add(
                person,
                types.Card,
                calendar.Today.AddDays(number == 53 ? 12 : 480),
                "id-card.png",
                calendar.Before(number == 14 ? 1 : 7),
                uploads
            );
            if (number == 53)
                card.Verify(decider, At(calendar.Before(5)));
        }
    }

    private DateTimeOffset At(DateOnly day) => clock.ToInstant(day, new TimeOnly(12, 0));

    private static bool TryPerson(DemoSeedContext context, int number, out Guid id)
    {
        try
        {
            id = context.Get($"employee:{number}");
            return true;
        }
        catch (KeyNotFoundException)
        {
            id = Guid.Empty;
            return false;
        }
    }

    private void SeedPassport(
        Types types,
        int number,
        Guid person,
        Guid decider,
        DateOnly joined,
        DemoCalendar calendar,
        List<Upload> uploads
    )
    {
        var days = number switch
        {
            15 => 21,
            41 => -20,
            47 => -10,
            _ => 400 + 17 * number,
        };
        var submitted = number == 24 ? joined : calendar.Before(25);
        var doc = Add(
            person,
            types.Passport,
            calendar.Today.AddDays(days),
            "passport.png",
            submitted,
            uploads
        );
        db.AddRange(
            new EmployeeDocumentFieldValue(doc.Id, types.Number.Id, $"SAMPLE-{number:D3}"),
            new EmployeeDocumentFieldValue(doc.Id, types.Country.Id, "Canada")
        );
        if (number == 41)
            doc.Reject(
                decider,
                At(calendar.Before(10)),
                "This passport has expired. Please upload your current one."
            );
        else if (number != 24)
            doc.Verify(decider, At(calendar.Before(22)));
    }

    private EmployeeDocument Add(
        Guid employeeId,
        DocumentType type,
        DateOnly? expiry,
        string file,
        DateOnly submitted,
        List<Upload> uploads
    )
    {
        var doc = new EmployeeDocument(employeeId, type.Id, expiry);
        db.AddRange(
            doc,
            StoredFile.Sample(FileOwnerKind.EmployeeDocumentFile, doc.Id, Sample(file))
        );
        uploads.Add(new Upload(doc, submitted));
        return doc;
    }

    private static SampleFile Sample(string name) =>
        SampleFiles.Find($"sample/{name}")
        ?? throw new InvalidOperationException($"Missing sample {name}.");

    private Types CreateTypes()
    {
        var identity = new DocumentFolder(DocumentFolderKind.Employee, "Identity", "");
        var employment = new DocumentFolder(DocumentFolderKind.Employee, "Employment", "");
        db.AddRange(identity, employment);
        var passport = CreateType(identity, "Passport", true, true);
        var card = CreateType(identity, "National ID card", false, true);
        var contract = CreateType(employment, "Employment contract", true, false);
        var degree = CreateType(employment, "Degree certificate", false, false);
        var number = new DocumentTypeField(
            passport.Id,
            "Passport number",
            CustomFieldType.Text,
            true,
            0
        );
        var country = new DocumentTypeField(
            passport.Id,
            "Issuing country",
            CustomFieldType.Text,
            true,
            1
        );
        db.AddRange(number, country);
        return new Types(contract, passport, degree, card, number, country);
    }

    private DocumentType CreateType(DocumentFolder folder, string name, bool mandatory, bool expiry)
    {
        var type = new DocumentType(folder.Id, name, "");
        type.Change(folder, name, "", mandatory, true, true, expiry);
        db.Add(type);
        return type;
    }

    private void SeedOrganizationDocuments()
    {
        var policies = new DocumentFolder(DocumentFolderKind.Organization, "Policies", "");
        var books = new DocumentFolder(DocumentFolderKind.Organization, "Handbooks", "");
        db.AddRange(policies, books);
        foreach (
            var (folder, name, file) in new[]
            {
                (policies, "Leave policy", "policy.pdf"),
                (policies, "Code of conduct", "policy.pdf"),
                (books, "Employee handbook", "handbook.pdf"),
                (books, "Benefits overview", "handbook.pdf"),
            }
        )
        {
            var doc = new OrganizationDocument(folder.Id, name, "", null);
            db.AddRange(
                doc,
                StoredFile.Sample(FileOwnerKind.OrganizationDocumentFile, doc.Id, Sample(file))
            );
        }
    }
}
