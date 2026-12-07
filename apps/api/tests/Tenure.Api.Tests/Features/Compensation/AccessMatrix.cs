using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Compensation;

/// <summary>The Compensation module's rows of the permission matrix (04-security.md AUTHZ-20).</summary>
public sealed class CompensationAccessMatrix : IAccessMatrix
{
    public IEnumerable<AccessRow> Rows =>
        [
            // Salary components: any Admin reads; only a holder changes (COMP-02).
            new("GET", "/api/v1/salary-components", AccessWords.Admin),
            new("GET", "/api/v1/salary-components/options", AccessWords.Admin),
            new("POST", "/api/v1/salary-components", AccessWords.Compensation),
            new("PUT", "/api/v1/salary-components/{id:guid}", AccessWords.Compensation),
            new("DELETE", "/api/v1/salary-components/{id:guid}", AccessWords.Compensation),
            // Pay structures and payslip previews: own via /me/*, others only with Comp (COMP-20, COMP-21).
            new("GET", "/api/v1/me/pay", AccessWords.Self),
            new("GET", "/api/v1/me/payslip-preview", AccessWords.Self),
            new("GET", "/api/v1/pay-structures", AccessWords.Compensation),
            new("GET", "/api/v1/pay-structures/{employeeId:guid}", AccessWords.Compensation),
            new("PUT", "/api/v1/pay-structures/{employeeId:guid}", AccessWords.Compensation),
            new(
                "GET",
                "/api/v1/pay-structures/{employeeId:guid}/payslip-preview",
                AccessWords.Compensation
            ),
            new(
                "POST",
                "/api/v1/pay-structures/{employeeId:guid}/components",
                AccessWords.Compensation
            ),
            new(
                "PUT",
                "/api/v1/pay-structures/{employeeId:guid}/components/{id:guid}",
                AccessWords.Compensation
            ),
            new(
                "DELETE",
                "/api/v1/pay-structures/{employeeId:guid}/components/{id:guid}",
                AccessWords.Compensation
            ),
            // Loan types: active options for anyone signed in; management for Admins (LOAN-01).
            new("GET", "/api/v1/loan-types", AccessWords.Admin),
            new("GET", "/api/v1/loan-types/options", AccessWords.Any),
            new("POST", "/api/v1/loan-types", AccessWords.Admin),
            new("PUT", "/api/v1/loan-types/{id:guid}", AccessWords.Admin),
            new("DELETE", "/api/v1/loan-types/{id:guid}", AccessWords.Admin),
            // Loans: own via /me/loans and /loans/{id} (self or Admin); decisions Admin-only (LOAN-12, LOAN-20).
            new("GET", "/api/v1/me/loans", AccessWords.Self),
            new("POST", "/api/v1/me/loans", AccessWords.Self),
            new("GET", "/api/v1/loans", AccessWords.Admin),
            new("GET", "/api/v1/loans/export", AccessWords.Admin),
            new("GET", "/api/v1/loans/{id:guid}", AccessWords.Self | AccessWords.Admin),
            new("PUT", "/api/v1/loans/{id:guid}", AccessWords.Self),
            new("POST", "/api/v1/loans/{id:guid}/withdraw", AccessWords.Self),
            new("POST", "/api/v1/loans/{id:guid}/approve", AccessWords.Admin),
            new("POST", "/api/v1/loans/{id:guid}/reject", AccessWords.Admin),
            new("POST", "/api/v1/loans/{id:guid}/mark-paid-out", AccessWords.Admin),
            new("POST", "/api/v1/loans/{id:guid}/mark-completed", AccessWords.Admin),
        ];
}
