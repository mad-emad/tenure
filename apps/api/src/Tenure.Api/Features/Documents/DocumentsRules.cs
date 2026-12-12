using System.Globalization;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Features.Documents.Domain;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Documents;

/// <summary>
/// Pure rules for Documents (02-rules/documents.md DOC-11, DOC-25, DOC-30 to DOC-32, DOC-51;
/// cross-cutting.md X-71).
/// </summary>
public static class DocumentsRules
{
    public const string AutoApprovalNote = "Approved automatically: no other approver";
    public const string AlreadyWaitingMessage =
        "A document of this type is already waiting for verification.";

    public const int MaxFields = 20;
    public const int MaxOrganizationDocumentFiles = 10;
    public const int ExpiringWindowDays = 30;
    public const int FieldValueMaxLength = 500;
    public const int SampleKeyMaxLength = 100;
    public const int FieldValuesJsonMaxLength = 20_000;

    public enum ExpiryState
    {
        None,
        Valid,
        Expiring,
        Expired,
    }

    public enum TypeComplianceState
    {
        Missing,
        Waiting,
        Verified,
    }

    public sealed record TypeEvaluation(
        TypeComplianceState State,
        ExpiryState Expiry,
        bool IsExpiring,
        bool IsExpired
    );

    public sealed record FieldDefinition(
        Guid Id,
        string Name,
        CustomFieldType Type,
        bool IsMandatory
    );

    /// <summary>
    /// One value as sent. The value cleans itself (X-80), so one of only spaces is empty and a
    /// mandatory field left that way is missing (X-71).
    /// </summary>
    public sealed record FieldInput
    {
        public FieldInput(Guid? documentTypeFieldId, string? value)
        {
            DocumentTypeFieldId = documentTypeFieldId;
            Value = value;
        }

        public Guid? DocumentTypeFieldId { get; init; }

        public string? Value
        {
            get;
            init => field = TextInput.Clean(value);
        }
    }

    public sealed record FieldProblem(int Index, string Member, string Message);

    /// <summary>DOC-30: expired when earlier than today; expiring when today &lt;= expiry &lt;= today + 30.</summary>
    public static ExpiryState GetExpiryState(DateOnly? expiresOn, DateOnly today)
    {
        if (expiresOn is not { } date)
        {
            return ExpiryState.None;
        }

        if (date < today)
        {
            return ExpiryState.Expired;
        }

        return date <= today.AddDays(ExpiringWindowDays) ? ExpiryState.Expiring : ExpiryState.Valid;
    }

    /// <summary>DOC-31: derives a person's state for a document type from their current (latest) upload.</summary>
    public static TypeEvaluation EvaluateTypeState(
        EmployeeDocumentStatus? currentStatus,
        DateOnly? currentExpiresOn,
        DateOnly today
    )
    {
        if (currentStatus is null or EmployeeDocumentStatus.Rejected)
        {
            return new TypeEvaluation(TypeComplianceState.Missing, ExpiryState.None, false, false);
        }

        var expiry = GetExpiryState(currentExpiresOn, today);
        if (expiry == ExpiryState.Expired)
        {
            return new TypeEvaluation(TypeComplianceState.Missing, expiry, false, true);
        }

        var state =
            currentStatus == EmployeeDocumentStatus.Waiting
                ? TypeComplianceState.Waiting
                : TypeComplianceState.Verified;
        return new TypeEvaluation(state, expiry, expiry == ExpiryState.Expiring, false);
    }

    /// <summary>DOC-32: mandatory type whose state is Missing for a person whose employment has not ended.</summary>
    public static bool IsRequiredOutstanding(
        bool isMandatory,
        EmployeeDocumentStatus? currentStatus,
        DateOnly? currentExpiresOn,
        DateOnly? employeeEndDate,
        DateOnly today
    ) =>
        isMandatory
        && !HasEmploymentEnded(employeeEndDate, today)
        && EvaluateTypeState(currentStatus, currentExpiresOn, today).State
            == TypeComplianceState.Missing;

    public static bool HasEmploymentEnded(DateOnly? endDate, DateOnly today) =>
        endDate is { } end && end < today;

    /// <summary>DOC-11: expiry is required and strictly later than today iff the type has an expiry.</summary>
    public static string? ValidateExpiryInput(bool hasExpiry, DateOnly? expiresOn, DateOnly today)
    {
        if (hasExpiry)
        {
            if (expiresOn is null)
            {
                return "An expiry date is required for this document type.";
            }

            if (expiresOn.Value <= today)
            {
                return "The expiry date must be later than today.";
            }

            return null;
        }

        return expiresOn is not null ? "This document type has no expiry date." : null;
    }

    /// <summary>DOC-25: Admin may delete any document; owner may delete Waiting or Rejected only.</summary>
    public static bool CanDelete(EmployeeDocumentStatus status, bool isAdmin, bool isSelf) =>
        isAdmin
        || (isSelf && status is EmployeeDocumentStatus.Waiting or EmployeeDocumentStatus.Rejected);

    /// <summary>X-71: checks submitted custom field values against the type's definitions.</summary>
    public static (
        IReadOnlyDictionary<Guid, string> Values,
        IReadOnlyList<FieldProblem> Problems
    ) CheckFieldValues(IReadOnlyList<FieldDefinition> fields, IReadOnlyList<FieldInput> inputs)
    {
        var byId = fields.ToDictionary(f => f.Id);
        var values = new Dictionary<Guid, string>();
        var problems = new List<FieldProblem>();
        var seen = new HashSet<Guid>();
        for (var i = 0; i < inputs.Count; i++)
        {
            CheckSingleInput(inputs[i], i, byId, seen, values, problems);
        }

        foreach (var field in fields.Where(f => f.IsMandatory && !values.ContainsKey(f.Id)))
        {
            var index = IndexOf(inputs, field.Id);
            if (problems.All(p => p.Index != index || index < 0))
            {
                problems.Add(new(index, "value", $"{field.Name} is required."));
            }
        }

        return (values, problems);
    }

    public static string? ValueProblem(FieldDefinition field, string value) =>
        field.Type switch
        {
            _ when value.Length > FieldValueMaxLength =>
                $"{field.Name} can be at most {FieldValueMaxLength} characters.",
            CustomFieldType.Number when !IsPlainNumber(value) =>
                $"{field.Name} must be a number. Use . as the decimal separator.",
            CustomFieldType.Date
                when !DateOnly.TryParseExact(
                    value,
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out _
                ) => $"{field.Name} must be a date (YYYY-MM-DD).",
            _ => null,
        };

    private static void CheckSingleInput(
        FieldInput input,
        int index,
        Dictionary<Guid, FieldDefinition> byId,
        HashSet<Guid> seen,
        Dictionary<Guid, string> values,
        List<FieldProblem> problems
    )
    {
        if (
            input.DocumentTypeFieldId is not { } fieldId
            || !byId.TryGetValue(fieldId, out var field)
        )
        {
            problems.Add(
                new(
                    index,
                    "documentTypeFieldId",
                    "This field does not belong to the document type."
                )
            );
            return;
        }

        if (!seen.Add(fieldId))
        {
            problems.Add(
                new(index, "documentTypeFieldId", $"{field.Name} has more than one value.")
            );
            return;
        }

        var text = input.Value ?? "";
        if (text.Length == 0)
        {
            return;
        }

        if (ValueProblem(field, text) is { } problem)
        {
            problems.Add(new(index, "value", problem));
            return;
        }

        values[fieldId] = text;
    }

    private static bool IsPlainNumber(string value)
    {
        var digits = value is ['-', .. var rest] ? rest : value;
        var parts = digits.Split('.');
        return parts.Length <= 2 && parts.All(p => p.Length > 0 && p.All(char.IsAsciiDigit));
    }

    private static int IndexOf(IReadOnlyList<FieldInput> inputs, Guid fieldId)
    {
        for (var i = 0; i < inputs.Count; i++)
        {
            if (inputs[i].DocumentTypeFieldId == fieldId)
            {
                return i;
            }
        }

        return -1;
    }
}
