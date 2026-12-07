using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Compensation.Domain;

namespace Tenure.Api.Features.Compensation.PayStructures;

/// <summary>
/// The payslip preview of the current month, computed from the pay structure as it is now and
/// never stored (COMP-30 to COMP-35). <see cref="Figures"/> is null when employment ended before
/// the month began; <see cref="EmploymentEndedOn"/> then says when (COMP-35).
/// </summary>
public sealed record PayslipPreviewResponse(
    DateOnly Month,
    string OrganizationName,
    PayPerson Employee,
    DateOnly? EmploymentEndedOn,
    PayslipPreviewResponse.Preview? Figures
)
{
    /// <summary>
    /// The lines and totals of COMP-31. <see cref="DeductionsExceedGross"/> shows the warning of
    /// COMP-33; <see cref="PartialMonth"/> the note that no proration is applied (COMP-34).
    /// </summary>
    public sealed record Preview(
        PaymentMethod PaymentMethod,
        decimal BasicSalary,
        IReadOnlyList<PayLine> Earnings,
        IReadOnlyList<PayLine> Deductions,
        IReadOnlyList<PayLine> Benefits,
        decimal GrossPay,
        decimal TotalDeductions,
        decimal NetPay,
        decimal TotalBenefits,
        bool DeductionsExceedGross,
        bool PartialMonth
    );

    public static async Task<PayslipPreviewResponse> LoadAsync(
        AppDbContext db,
        OrgClock clock,
        Guid employeeId,
        CancellationToken ct
    )
    {
        var today = clock.Today;
        var person = await PayPerson.RequireAsync(db, employeeId, ct);
        var organizationName = await db.CurrentOrganization.Select(o => o.Name).SingleAsync(ct);
        var month = CompensationRules.Month(today).First;
        if (!CompensationRules.HasPreview(person.EndDate, today))
        {
            return new PayslipPreviewResponse(
                month,
                organizationName,
                person,
                person.EndDate,
                null
            );
        }

        var structure = await db.Set<PayStructure>()
            .AsNoTracking()
            .SingleAsync(p => p.EmployeeId == employeeId, ct);
        var assignments = await PayData.AssignmentsAsync(db, [employeeId], ct);
        var figures = CompensationRules.Figures(
            structure.BasicSalary,
            assignments.Select(a => a.Input)
        );
        return new PayslipPreviewResponse(
            month,
            organizationName,
            person,
            null,
            new Preview(
                structure.PaymentMethod,
                structure.BasicSalary,
                figures.Earnings,
                figures.Deductions,
                figures.Benefits,
                figures.GrossPay,
                figures.TotalDeductions,
                figures.NetPay,
                figures.TotalBenefits,
                figures.TotalDeductions > figures.GrossPay,
                CompensationRules.IsPartialMonth(person.JoiningDate, person.EndDate, today)
            )
        );
    }
}
