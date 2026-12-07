namespace Tenure.Api.Features.People.EmployeeImports;

/// <summary>The columns of the employee import, with their header text exactly (PPL-52).</summary>
public static class ImportColumns
{
    public const string EmployeeNumber = "Employee number";
    public const string FullName = "Full name";
    public const string WorkEmail = "Work email";
    public const string Company = "Company";
    public const string Department = "Department";
    public const string JobTitle = "Job title";
    public const string ReportingManager = "Reporting manager";
    public const string JoiningDate = "Joining date";
    public const string WorkType = "Work type";
    public const string TimeType = "Time type";
    public const string NoticePeriod = "Notice period";
    public const string WorkLocation = "Work location";
    public const string Shift = "Shift";
    public const string Phone = "Phone";
    public const string PersonalEmail = "Personal email";
    public const string Address = "Address";
    public const string DateOfBirth = "Date of birth";
    public const string Gender = "Gender";
    public const string Nationality = "Nationality";
    public const string MaritalStatus = "Marital status";
    public const string EmergencyContactName = "Emergency contact name";
    public const string EmergencyContactPhone = "Emergency contact phone";
    public const string EmergencyContactRelation = "Emergency contact relationship";

    /// <summary>Every column in template order.</summary>
    public static readonly IReadOnlyList<string> All =
    [
        EmployeeNumber,
        FullName,
        WorkEmail,
        Company,
        Department,
        JobTitle,
        ReportingManager,
        JoiningDate,
        WorkType,
        TimeType,
        NoticePeriod,
        WorkLocation,
        Shift,
        Phone,
        PersonalEmail,
        Address,
        DateOfBirth,
        Gender,
        Nationality,
        MaritalStatus,
        EmergencyContactName,
        EmergencyContactPhone,
        EmergencyContactRelation,
    ];

    /// <summary>Required for a new person (the template marks them with <c>*</c>).</summary>
    public static readonly IReadOnlyList<string> RequiredForNew =
    [
        FullName,
        WorkEmail,
        Company,
        JoiningDate,
        Shift,
    ];
}
