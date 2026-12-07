using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.People.Profile;

/// <summary>
/// <c>PUT /api/v1/me/profile</c>: a person changes their own phone, personal email, address and
/// emergency contact, and nothing else: the request has no other field (PPL-03, AUTHZ-31). The
/// audit event names the changed fields without their values (ACT-05).
/// </summary>
public static class UpdateMyProfile
{
    public sealed record Request
    {
        [StringLength(Employee.PhoneMaxLength), RegularExpression(PeopleRules.PhonePattern)]
        public string? Phone
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [StringLength(PeopleRules.PersonalEmailMaxLength), EmailAddress]
        public string? PersonalEmail
        {
            get;
            init => field = PeopleRules.OptionalEmail(value);
        }

        [StringLength(Employee.AddressMaxLength)]
        public string? Address
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [StringLength(Employee.EmergencyContactNameMaxLength)]
        public string? EmergencyContactName
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [StringLength(Employee.PhoneMaxLength), RegularExpression(PeopleRules.PhonePattern)]
        public string? EmergencyContactPhone
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [StringLength(Employee.EmergencyContactRelationMaxLength)]
        public string? EmergencyContactRelation
        {
            get;
            init => field = TextInput.Clean(value);
        }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("", Handle)
            .WithName(nameof(UpdateMyProfile))
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<NoContent> Handle(
        Request request,
        AppDbContext db,
        CurrentUser user,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var employee = await db.RequireAsync<Employee>(user.EmployeeId, ct);
        var changes = new ChangeSet();
        changes.Add("phone", employee.Phone, request.Phone, sensitive: true);
        changes.Add(
            "personalEmail",
            employee.PersonalEmail,
            request.PersonalEmail ?? "",
            sensitive: true
        );
        changes.Add("address", employee.Address, request.Address, sensitive: true);
        changes.Add(
            "emergencyContactName",
            employee.EmergencyContactName,
            request.EmergencyContactName,
            sensitive: true
        );
        changes.Add(
            "emergencyContactPhone",
            employee.EmergencyContactPhone,
            request.EmergencyContactPhone,
            sensitive: true
        );
        changes.Add(
            "emergencyContactRelation",
            employee.EmergencyContactRelation,
            request.EmergencyContactRelation,
            sensitive: true
        );
        if (!changes.Any)
        {
            return TypedResults.NoContent();
        }

        employee.ChangeContactDetails(
            request.Phone ?? "",
            request.PersonalEmail ?? "",
            request.Address ?? "",
            request.EmergencyContactName ?? "",
            request.EmergencyContactPhone ?? "",
            request.EmergencyContactRelation ?? ""
        );
        activity.Record(ActivityAction.Updated, employee, new ActivityDetails(changes.Changes));
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
