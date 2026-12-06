namespace Tenure.Api.Common.Auth;

/// <summary>The kinds of decision of 04-security.md AUTHZ-11.</summary>
public enum DecisionKind
{
    /// <summary>Approve or reject a leave request; cancel approved future leave.</summary>
    Leave,

    /// <summary>Approve or reject an attendance correction.</summary>
    AttendanceCorrection,

    /// <summary>Approve or reject an expense claim.</summary>
    ExpenseClaim,

    /// <summary>Mark an approved expense claim paid.</summary>
    ExpensePayment,

    /// <summary>Approve or reject a loan.</summary>
    Loan,

    /// <summary>Mark a loan paid out or completed (the sole-Admin exception of AUTHZ-14 applies).</summary>
    LoanPayment,

    /// <summary>Approve or reject a resignation or a termination.</summary>
    Exit,

    /// <summary>Verify or reject a document.</summary>
    Document,
}
