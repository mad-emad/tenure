using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Announcements.Domain;
using Tenure.Api.Features.Assets.Domain;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Documents.Domain;
using Tenure.Api.Features.Exits.Domain;
using Tenure.Api.Features.Expenses.Domain;
using Tenure.Api.Features.Hiring.Domain;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;
using PraiseBadge = Tenure.Api.Features.Praise.Domain.PraiseBadge;
using PraiseRow = Tenure.Api.Features.Praise.Domain.Praise;

namespace Tenure.Api.Tests.Persistence;

/// <summary>
/// An organization with at least one valid row in every organization-owned table, made through
/// the entities' own constructors (03-data-model.md DM-8). <see cref="Ids"/> names one row of
/// each table by its table name, plus <c>admin</c> and <c>person</c>, for the SQL of the
/// constraint tests.
/// </summary>
public sealed class FullOrganization
{
    private FullOrganization(TestOrganization organization, IReadOnlyDictionary<string, Guid> ids)
    {
        Organization = organization;
        Ids = ids;
    }

    public TestOrganization Organization { get; }

    public IReadOnlyDictionary<string, Guid> Ids { get; }

    public static async Task<FullOrganization> CreateAsync(ApiFactory api, CancellationToken ct)
    {
        var organization = await TestOrganization.CreateAsync(api, ct);
        var person = await organization.AddPersonAsync(ct, "Pia Person", activated: false);
        var ids = new Dictionary<string, Guid>(StringComparer.Ordinal)
        {
            ["organizations"] = organization.Id,
            ["companies"] = organization.CompanyId,
            ["admin"] = organization.Admin.Id,
            ["person"] = person.Id,
        };

        await organization.WriteAsync(
            async (_, db) =>
            {
                var now = api.Clock.GetUtcNow();
                var today = organization.Today;
                var account = await db.Set<Account>().SingleAsync(a => a.Id == person.Id, ct);
                var employee = await db.Set<Employee>().SingleAsync(e => e.Id == person.Id, ct);
                var structure = AddStructure(db, ids, organization, person.Id, employee, now);
                AddIdentity(db, ids, account, now);
                AddAttendance(db, ids, person.Id, today, now);
                AddLeave(db, ids, person.Id, today);
                AddCompensation(db, ids, organization.Admin.Id, person.Id);
                AddExpenses(db, ids, person.Id, today);
                AddAssets(db, ids, person.Id, today, now);
                AddDocuments(db, ids, person.Id, today);
                AddHiring(db, ids, organization.CompanyId, structure, person.Id, today);
                AddEngagement(db, ids, organization, person.Id, now);
            },
            ct
        );

        return new FullOrganization(organization, ids);
    }

    private static Guid AddStructure(
        AppDbContext db,
        Dictionary<string, Guid> ids,
        TestOrganization organization,
        Guid personId,
        Employee employee,
        DateTimeOffset now
    )
    {
        var department = new Department("Research", "");
        var milestone = new Milestone(2020, "Founded", "");
        var boardMember = new BoardMember("Board Person", BoardMemberRole.Chairman);
        employee.AssignDepartment(department.Id);
        var onPerson = Comment.OnEmployee(personId, organization.Admin.Id, "A note");
        var onCompany = Comment.OnCompany(organization.CompanyId, organization.Admin.Id, "A note");
        db.AddRange(department, milestone, boardMember, onPerson, onCompany);
        db.Add(new CommentMention(onPerson.Id, personId, now));
        // The person's pay structure; the first Admin's comes from the Minimal profile (DM-70).
        db.Add(new PayStructure(personId));

        ids["departments"] = department.Id;
        ids["milestones"] = milestone.Id;
        ids["board_members"] = boardMember.Id;
        ids["comments"] = onPerson.Id;
        ids["company_comment"] = onCompany.Id;
        ids["employees"] = personId;
        ids["accounts"] = personId;
        ids["pay_structures"] = personId;
        return department.Id;
    }

    private static void AddIdentity(
        AppDbContext db,
        Dictionary<string, Guid> ids,
        Account account,
        DateTimeOffset now
    )
    {
        var (token, _) = AccountToken.Create(account, TokenPurpose.Invitation, now);
        var signIn = new SignInEvent(account.Id, now);
        db.AddRange(token, signIn);
        ids["account_tokens"] = token.Id;
        ids["sign_in_events"] = signIn.Id;
    }

    private static void AddAttendance(
        AppDbContext db,
        Dictionary<string, Guid> ids,
        Guid personId,
        DateOnly today,
        DateTimeOffset now
    )
    {
        var shift = new Shift(
            "Night shift",
            new TimeOnly(9, 0),
            new TimeOnly(17, 0),
            480,
            240,
            Shift.DefaultWorkingDays
        );
        var holidaySet = new HolidaySet("Public holidays", "", 1.5m);
        var holiday = new Holiday(holidaySet.Id, today.AddDays(30), "Founders' day");
        var assignment = new ShiftAssignment(personId, shift.Id, today, "");
        var day = new AttendanceDay(personId, today);
        var punch = new AttendancePunch(day.Id, PunchKind.CheckIn, now, PunchSource.Admin);
        var correction = new AttendanceCorrection(
            personId,
            today.AddDays(-1),
            "Forgot to check out",
            now.AddDays(-1),
            now.AddDays(-1).AddHours(8)
        );
        db.AddRange(shift, holidaySet, holiday, assignment, day, punch, correction);
        db.Add(new ShiftHolidaySet(shift.Id, holidaySet.Id, now));

        ids["shifts"] = shift.Id;
        ids["holiday_sets"] = holidaySet.Id;
        ids["holidays"] = holiday.Id;
        ids["shift_assignments"] = assignment.Id;
        ids["attendance_days"] = day.Id;
        ids["attendance_punches"] = punch.Id;
        ids["attendance_corrections"] = correction.Id;
    }

    private static void AddLeave(
        AppDbContext db,
        Dictionary<string, Guid> ids,
        Guid personId,
        DateOnly today
    )
    {
        var policy = LeavePolicy.Paid(
            "Annual leave",
            today.AddYears(-1),
            20m,
            AccrualFrequency.Monthly,
            GrantTiming.StartOfPeriod,
            ResetFrequency.Yearly
        );
        var adjustment = new LeaveBalanceAdjustment(personId, policy.Id, 5m, today, "Opening");
        var request = new LeaveRequest(personId, policy.Id, today.AddDays(7), today.AddDays(7), "");
        var day = new LeaveRequestDay(request, today.AddDays(7), DayHalf.Morning);
        db.AddRange(policy, adjustment, request, day);

        ids["leave_policies"] = policy.Id;
        ids["leave_balance_adjustments"] = adjustment.Id;
        ids["leave_requests"] = request.Id;
        ids["leave_request_days"] = day.Id;
    }

    private static void AddCompensation(
        AppDbContext db,
        Dictionary<string, Guid> ids,
        Guid adminId,
        Guid personId
    )
    {
        var component = new SalaryComponent("Housing allowance", "", SalaryComponentKind.Earning);
        var assigned = PayStructureComponent.Flat(adminId, component.Id, 100m);
        var loanType = new LoanType("Salary advance", "");
        var loan = new Loan(personId, loanType.Id, 500m, "");
        db.AddRange(component, assigned, loanType, loan);

        ids["salary_components"] = component.Id;
        ids["pay_structure_components"] = assigned.Id;
        ids["loan_types"] = loanType.Id;
        ids["loans"] = loan.Id;
    }

    private static void AddExpenses(
        AppDbContext db,
        Dictionary<string, Guid> ids,
        Guid personId,
        DateOnly today
    )
    {
        var category = new ExpenseCategory("Travel", "");
        var field = new ExpenseCategoryField(
            category.Id,
            "Kilometres",
            CustomFieldType.Number,
            false,
            0
        );
        var request = new ExpenseRequest(personId, "Client visit");
        var item = new ExpenseItem(request.Id, category.Id, "Train", today, 42.5m);
        var value = new ExpenseItemFieldValue(item.Id, field.Id, "120");
        db.AddRange(category, field, request, item, value);

        ids["expense_categories"] = category.Id;
        ids["expense_category_fields"] = field.Id;
        ids["expense_requests"] = request.Id;
        ids["expense_items"] = item.Id;
        ids["expense_item_field_values"] = value.Id;
    }

    private static void AddAssets(
        AppDbContext db,
        Dictionary<string, Guid> ids,
        Guid personId,
        DateOnly today,
        DateTimeOffset now
    )
    {
        var category = new AssetCategory("IT equipment", "");
        var type = new AssetType(category.Id, "Laptop", "");
        var asset = new Asset(type.Id, "LAP-001", "Laptop 1", today);
        var entry = new AssetHistoryEntry(
            asset.Id,
            AssetHistoryKind.Returned,
            now,
            null,
            personId,
            null,
            null,
            ""
        );
        db.AddRange(category, type, asset, entry);

        ids["asset_categories"] = category.Id;
        ids["asset_types"] = type.Id;
        ids["assets"] = asset.Id;
        ids["asset_history_entries"] = entry.Id;
    }

    private static void AddDocuments(
        AppDbContext db,
        Dictionary<string, Guid> ids,
        Guid personId,
        DateOnly today
    )
    {
        var employeeFolder = new DocumentFolder(DocumentFolderKind.Employee, "Identity", "");
        var organizationFolder = new DocumentFolder(
            DocumentFolderKind.Organization,
            "Policies",
            ""
        );
        var type = new DocumentType(employeeFolder.Id, "Passport", "");
        var field = new DocumentTypeField(type.Id, "Number", CustomFieldType.Text, true, 0);
        var document = new EmployeeDocument(personId, type.Id, null);
        var value = new EmployeeDocumentFieldValue(document.Id, field.Id, "X1234567");
        var handbook = new OrganizationDocument(
            organizationFolder.Id,
            "Handbook",
            "",
            today.AddYears(1)
        );
        db.AddRange(employeeFolder, organizationFolder, type, field, document, value, handbook);

        ids["document_folders"] = employeeFolder.Id;
        ids["document_types"] = type.Id;
        ids["document_type_fields"] = field.Id;
        ids["employee_documents"] = document.Id;
        ids["employee_document_field_values"] = value.Id;
        ids["organization_documents"] = handbook.Id;
    }

    private static void AddHiring(
        AppDbContext db,
        Dictionary<string, Guid> ids,
        Guid companyId,
        Guid departmentId,
        Guid personId,
        DateOnly today
    )
    {
        var candidate = new Candidate("Cara Candidate", "cara@example.test");
        var task = new CandidateTask(
            candidate.Id,
            "Case study",
            "",
            today,
            today.AddDays(3),
            personId
        );
        var offer = new JobOffer(
            candidate.Id,
            "Analyst",
            companyId,
            departmentId,
            today.AddDays(30),
            today.AddDays(10)
        );
        var exit = new ExitRequest(
            personId,
            personId,
            ExitKind.Resignation,
            today.AddDays(30),
            "Moving away",
            false
        );
        db.AddRange(candidate, task, offer, exit);

        ids["candidates"] = candidate.Id;
        ids["candidate_tasks"] = task.Id;
        ids["job_offers"] = offer.Id;
        ids["exit_requests"] = exit.Id;
    }

    private static void AddEngagement(
        AppDbContext db,
        Dictionary<string, Guid> ids,
        TestOrganization organization,
        Guid personId,
        DateTimeOffset now
    )
    {
        var adminId = organization.Admin.Id;
        var announcement = new Announcement(adminId, "Welcome", "Hello everyone");
        var comment = new AnnouncementComment(announcement.Id, null, personId, "Thanks");
        var praise = new PraiseRow(adminId, personId, PraiseBadge.TeamPlayer, "Great work");
        var notification = new Notification(
            personId,
            NotificationKind.PraiseReceived,
            nameof(PraiseRow),
            praise.Id,
            adminId,
            "{}",
            now
        );
        var file = StoredFile.Upload(
            FileOwnerKind.EmployeePicture,
            personId,
            "picture.png",
            "image/png",
            10,
            $"org/{organization.Id}/{Guid.NewGuid()}"
        );
        var audit = new AuditEvent(
            now,
            adminId,
            "Admin",
            "praise.created",
            nameof(PraiseRow),
            praise.Id,
            "Great work",
            null,
            ""
        );
        db.AddRange(announcement, comment, praise, notification, file, audit);
        db.AddRange(
            new AnnouncementLike(announcement.Id, personId, now),
            new AnnouncementCommentLike(comment.Id, adminId, now),
            new AnnouncementMention(announcement.Id, personId, now),
            new AnnouncementCommentMention(comment.Id, adminId, now)
        );

        ids["announcements"] = announcement.Id;
        ids["announcement_comments"] = comment.Id;
        ids["praises"] = praise.Id;
        ids["notifications"] = notification.Id;
        ids["stored_files"] = file.Id;
        ids["audit_events"] = audit.Id;
    }
}
