using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.People.Employees;

/// <summary>
/// <c>PUT /api/v1/employees/{id}</c>: an Admin edits a person's card, employment, personal,
/// contact and emergency-contact fields (PPL-04). The work email, account kind, access, end of
/// employment and pay each have their own endpoint (AUTHZ-31). One audit event lists only the
/// fields that changed, sensitive ones without their values (X-45, ACT-05).
/// </summary>
public static class UpdateEmployee
{
    public sealed record Request : PersonDetailsRequest;

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("/{id:guid}", Handle)
            .WithName(nameof(UpdateEmployee))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<NoContent> Handle(
        Guid id,
        Request request,
        AppDbContext db,
        PersonWriter writer,
        PeopleGuards guards,
        OrphanedApprovals approvals,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var employee = await db.RequireAsync<Employee>(id, ct);
        var fields = request.ToFields("");
        await db.RequireReferenceAsync<Company>(fields.CompanyId, "companyId", ct);
        if (fields.DepartmentId is { } departmentId)
        {
            await db.RequireReferenceAsync<Department>(departmentId, "departmentId", ct);
        }

        writer.EnsureDateOfBirth(fields.DateOfBirth, "dateOfBirth");
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var managerChanged = employee.ReportingManagerId != fields.ReportingManagerId;
        if (managerChanged)
        {
            await guards.EnsureNotDemoPersonAsync(id, ct);
            if (fields.ReportingManagerId is { } managerId)
            {
                await guards.EnsureManagerAsync(id, managerId, "reportingManagerId", ct);
            }
        }

        if (employee.JoiningDate != fields.JoiningDate)
        {
            await MoveJoiningDateAsync(employee, fields.JoiningDate, writer, guards, ct);
        }

        var changes = Compare(employee, fields);
        if (!changes.Any)
        {
            return TypedResults.NoContent();
        }

        PersonWriter.Apply(employee, fields);
        activity.Record(
            ActivityAction.Updated,
            employee,
            new ActivityDetails(await changes.NamedAsync(db, ct))
        );
        await db.SaveChangesAsync(ct);
        if (managerChanged)
        {
            // A new reporting line can leave a Waiting step with no eligible decider (X-47).
            await approvals.TakeOrphanedStepsAsync(ct);
            await db.SaveChangesAsync(ct);
        }

        await transaction.CommitAsync(ct);
        return TypedResults.NoContent();
    }

    // PPL-06: the new date is valid, nothing is recorded before it, and the first shift follows it.
    private static async Task MoveJoiningDateAsync(
        Employee employee,
        DateOnly joiningDate,
        PersonWriter writer,
        PeopleGuards guards,
        CancellationToken ct
    )
    {
        writer.EnsureJoiningDate(joiningDate, "joiningDate");
        var problem = await guards.JoiningDateProblemAsync(
            employee.Id,
            joiningDate,
            employee.EndDate,
            ct
        );
        if (problem is not null)
        {
            throw new InvalidRequestException("joiningDate", problem);
        }

        await guards.EnsureNoRecordsBeforeAsync(employee.Id, joiningDate, ct);
        await writer.MoveFirstShiftAsync(employee.Id, joiningDate, ct);
    }

    internal static ChangeSet Compare(Employee e, PersonFields f)
    {
        var changes = new ChangeSet();
        changes.Add("name", e.Name, f.Name);
        changes.Add("companyId", e.CompanyId, f.CompanyId);
        changes.Add("departmentId", e.DepartmentId, f.DepartmentId);
        changes.Add("reportingManagerId", e.ReportingManagerId, f.ReportingManagerId);
        changes.Add("jobTitle", e.JobTitle, f.JobTitle);
        changes.Add("joiningDate", e.JoiningDate, f.JoiningDate);
        changes.Add("workType", e.WorkType, f.WorkType);
        changes.Add("timeType", e.TimeType, f.TimeType);
        changes.Add("noticePeriod", e.NoticePeriod, f.NoticePeriod);
        changes.Add("workLocation", e.WorkLocation, f.WorkLocation);
        changes.Add("gender", e.Gender, f.Gender, sensitive: true);
        changes.Add("dateOfBirth", e.DateOfBirth, f.DateOfBirth, sensitive: true);
        changes.Add("nationality", e.Nationality, f.Nationality, sensitive: true);
        changes.Add("maritalStatus", e.MaritalStatus, f.MaritalStatus, sensitive: true);
        CompareContact(changes, e, f);
        return changes;
    }

    internal static void CompareContact(ChangeSet changes, Employee e, PersonFields f)
    {
        changes.Add("phone", e.Phone, f.Phone, sensitive: true);
        changes.Add("personalEmail", e.PersonalEmail, f.PersonalEmail, sensitive: true);
        changes.Add("address", e.Address, f.Address, sensitive: true);
        changes.Add(
            "emergencyContactName",
            e.EmergencyContactName,
            f.EmergencyContactName,
            sensitive: true
        );
        changes.Add(
            "emergencyContactPhone",
            e.EmergencyContactPhone,
            f.EmergencyContactPhone,
            sensitive: true
        );
        changes.Add(
            "emergencyContactRelation",
            e.EmergencyContactRelation,
            f.EmergencyContactRelation,
            sensitive: true
        );
    }
}
