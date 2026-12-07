using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.People;

/// <summary>The People module's rows of the permission matrix (04-security.md AUTHZ-20).</summary>
public sealed class PeopleAccessMatrix : IAccessMatrix
{
    private const string Employees = "/api/v1/employees";
    private const string Imports = "/api/v1/employee-imports";
    private const string Comments = "/api/v1/record-comments";
    private const string Profile = "/api/v1/me/profile";

    public IEnumerable<AccessRow> Rows =>
        [
            // The directory and a person's card are for anyone signed in (PPL-60, PPL-62).
            new("GET", $"{Employees}/directory", AccessWords.Any),
            new("GET", $"{Employees}/{{id:guid}}", AccessWords.Any),
            // The private profile is for self and Admin only; a manager is refused (PPL-62).
            new(
                "GET",
                $"{Employees}/{{id:guid}}/profile",
                AccessWords.Self | AccessWords.Admin,
                id => $"{Employees}/{id}/profile"
            ),
            // The people list, its export and every Admin action on a person (PPL-04, PPL-20 to
            // PPL-49, PPL-61).
            new("GET", Employees, AccessWords.Admin),
            new("GET", $"{Employees}/export", AccessWords.Admin),
            new("GET", $"{Employees}/form-options", AccessWords.Admin),
            new("POST", Employees, AccessWords.Admin),
            new("PUT", $"{Employees}/{{id:guid}}", AccessWords.Admin),
            new("PUT", $"{Employees}/{{id:guid}}/work-email", AccessWords.Admin),
            new("PUT", $"{Employees}/{{id:guid}}/account-kind", AccessWords.Admin),
            new("POST", $"{Employees}/{{id:guid}}/invitation", AccessWords.Admin),
            new("POST", $"{Employees}/invitations", AccessWords.Admin),
            new("POST", $"{Employees}/{{id:guid}}/password-reset-link", AccessWords.Admin),
            new("POST", $"{Employees}/{{id:guid}}/cancel-invitation", AccessWords.Admin),
            new("POST", $"{Employees}/{{id:guid}}/end-employment", AccessWords.Admin),
            new("POST", $"{Employees}/{{id:guid}}/clear-end-date", AccessWords.Admin),
            new("POST", $"{Employees}/{{id:guid}}/reactivate", AccessWords.Admin),
            new("POST", $"{Employees}/{{id:guid}}/suspend-access", AccessWords.Admin),
            new("POST", $"{Employees}/{{id:guid}}/restore-access", AccessWords.Admin),
            // Only a holder grants or revokes the compensation permission (PPL-86).
            new(
                "PUT",
                $"{Employees}/{{id:guid}}/compensation-permission",
                AccessWords.Compensation
            ),
            // The import is Admin only (PPL-50).
            new("GET", $"{Imports}/template", AccessWords.Admin),
            new("POST", $"{Imports}/preview", AccessWords.Admin),
            new("POST", Imports, AccessWords.Admin),
            // Record comments are written and read by Admins only (PPL-70).
            new("GET", Comments, AccessWords.Admin),
            new("POST", Comments, AccessWords.Admin),
            new("PUT", $"{Comments}/{{id:guid}}", AccessWords.Admin),
            new("DELETE", $"{Comments}/{{id:guid}}", AccessWords.Admin),
            // Everyone edits their own contact details and picture (PPL-03).
            new("GET", Profile, AccessWords.Self),
            new("PUT", Profile, AccessWords.Self),
            new("PUT", $"{Profile}/picture", AccessWords.Self),
            new("DELETE", $"{Profile}/picture", AccessWords.Self),
        ];
}
