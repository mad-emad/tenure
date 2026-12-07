using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Export;

namespace Tenure.Api.Features.People.EmployeeImports;

/// <summary>
/// <c>GET /api/v1/employee-imports/template</c>: the import workbook with every column of PPL-52
/// and one example row (PPL-50).
/// </summary>
public static class GetImportTemplate
{
    private static readonly IReadOnlyDictionary<string, object?> Example = new Dictionary<
        string,
        object?
    >(StringComparer.Ordinal)
    {
        [ImportColumns.EmployeeNumber] = "",
        [ImportColumns.FullName] = "Alex Example",
        [ImportColumns.WorkEmail] = "alex.example@example.com",
        [ImportColumns.Company] = "Your company name",
        [ImportColumns.Department] = "Engineering",
        [ImportColumns.JobTitle] = "Software engineer",
        [ImportColumns.ReportingManager] = "",
        [ImportColumns.JoiningDate] = new DateOnly(2027, 1, 4),
        [ImportColumns.WorkType] = "Permanent",
        [ImportColumns.TimeType] = "Full time",
        [ImportColumns.NoticePeriod] = "One month",
        [ImportColumns.WorkLocation] = "Main office",
        [ImportColumns.Shift] = "Your shift name",
        [ImportColumns.Phone] = "+1 555 0100",
        [ImportColumns.PersonalEmail] = "alex@example.com",
        [ImportColumns.Address] = "1 Example Street",
        [ImportColumns.DateOfBirth] = new DateOnly(1990, 5, 17),
        [ImportColumns.Gender] = "Prefer not to say",
        [ImportColumns.Nationality] = "",
        [ImportColumns.MaritalStatus] = "",
        [ImportColumns.EmergencyContactName] = "Sam Example",
        [ImportColumns.EmergencyContactPhone] = "+1 555 0101",
        [ImportColumns.EmergencyContactRelation] = "Sibling",
    };

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/template", Handle)
            .WithName(nameof(GetImportTemplate))
            .Produces<byte[]>(
                StatusCodes.Status200OK,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
            )
            .RequireAuthorization(Policies.Admin);

    internal static FileContentHttpResult Handle() =>
        TypedResults.File(
            Exporter.Xlsx(
                [Example],
                [
                    .. ImportColumns.All.Select(c => new ExportColumn<
                        IReadOnlyDictionary<string, object?>
                    >(c, row => row[c])),
                ],
                TimeZoneInfo.Utc
            ),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "employee-import-template.xlsx"
        );
}
