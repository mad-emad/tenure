using System.Globalization;
using Tenure.Api.Features.Documents.Domain;
using Tenure.Api.Features.Organization.Domain;
using static Tenure.Api.Features.Documents.DocumentsRules;

namespace Tenure.Api.Tests.Features.Documents;

[Trait("Kind", "Unit")]
public sealed class DocumentsRulesTests
{
    // The worked example of 02-rules/documents.md (DOC-30, DOC-31): today is 6 December 2026.
    private static readonly DateOnly Today = new(2026, 12, 6);

    private static DateOnly Date(string value) =>
        DateOnly.Parse(value, CultureInfo.InvariantCulture);

    [Theory]
    [Trait("Req", "DOC-30")]
    [InlineData(null, ExpiryState.None)]
    [InlineData("2026-12-05", ExpiryState.Expired)] // passport: the day before today
    [InlineData("2026-12-06", ExpiryState.Expiring)] // driving licence: still valid today
    [InlineData("2027-01-05", ExpiryState.Expiring)] // work permit: today + 30
    [InlineData("2027-01-06", ExpiryState.Valid)] // work permit: today + 31
    public void Worked_example_expiry_states(string? expiresOn, ExpiryState expected) =>
        Assert.Equal(expected, GetExpiryState(expiresOn is null ? null : Date(expiresOn), Today));

    [Theory]
    [Trait("Req", "DOC-31")]
    [InlineData(null, null, TypeComplianceState.Missing, false, false)]
    [InlineData(EmployeeDocumentStatus.Rejected, null, TypeComplianceState.Missing, false, false)]
    [InlineData(
        EmployeeDocumentStatus.Rejected,
        "2026-12-05",
        TypeComplianceState.Missing,
        false,
        false
    )]
    [InlineData(
        EmployeeDocumentStatus.Verified,
        "2026-12-05",
        TypeComplianceState.Missing,
        false,
        true
    )]
    [InlineData(
        EmployeeDocumentStatus.Waiting,
        "2026-12-05",
        TypeComplianceState.Missing,
        false,
        true
    )]
    [InlineData(EmployeeDocumentStatus.Waiting, null, TypeComplianceState.Waiting, false, false)]
    [InlineData(
        EmployeeDocumentStatus.Waiting,
        "2026-12-06",
        TypeComplianceState.Waiting,
        true,
        false
    )]
    [InlineData(
        EmployeeDocumentStatus.Verified,
        "2027-01-05",
        TypeComplianceState.Verified,
        true,
        false
    )]
    [InlineData(
        EmployeeDocumentStatus.Verified,
        "2027-01-06",
        TypeComplianceState.Verified,
        false,
        false
    )]
    public void State_for_a_type_follows_the_current_document(
        EmployeeDocumentStatus? status,
        string? expiresOn,
        TypeComplianceState state,
        bool expiring,
        bool expired
    )
    {
        var result = EvaluateTypeState(status, expiresOn is null ? null : Date(expiresOn), Today);

        Assert.Equal(
            (state, expiring, expired),
            (
                result.State,
                result.Expiry == ExpiryState.Expiring,
                result.Expiry == ExpiryState.Expired
            )
        );
    }

    [Theory]
    [Trait("Req", "DOC-32")]
    [InlineData(true, null, null, null, true)]
    [InlineData(true, EmployeeDocumentStatus.Verified, "2026-12-05", null, true)]
    [InlineData(true, EmployeeDocumentStatus.Verified, "2026-12-06", null, false)]
    [InlineData(true, EmployeeDocumentStatus.Waiting, null, null, false)]
    [InlineData(false, null, null, null, false)]
    [InlineData(true, null, null, "2026-12-06", true)] // the last day still counts
    [InlineData(true, null, null, "2026-12-05", false)] // employment has ended
    public void Required_outstanding_is_a_missing_mandatory_type_of_a_current_employee(
        bool mandatory,
        EmployeeDocumentStatus? status,
        string? expiresOn,
        string? endDate,
        bool expected
    ) =>
        Assert.Equal(
            expected,
            IsRequiredOutstanding(
                mandatory,
                status,
                expiresOn is null ? null : Date(expiresOn),
                endDate is null ? null : Date(endDate),
                Today
            )
        );

    [Theory]
    [Trait("Req", "DOC-11")]
    [InlineData(true, null, "An expiry date is required for this document type.")]
    [InlineData(true, "2026-12-06", "The expiry date must be later than today.")]
    [InlineData(true, "2026-12-07", null)]
    [InlineData(false, "2026-12-07", "This document type has no expiry date.")]
    [InlineData(false, null, null)]
    public void Expiry_is_required_exactly_when_the_type_has_one(
        bool hasExpiry,
        string? expiresOn,
        string? expected
    ) =>
        Assert.Equal(
            expected,
            ValidateExpiryInput(hasExpiry, expiresOn is null ? null : Date(expiresOn), Today)
        );

    [Theory]
    [Trait("Req", "DOC-25")]
    [InlineData(EmployeeDocumentStatus.Waiting, false, true, true)]
    [InlineData(EmployeeDocumentStatus.Rejected, false, true, true)]
    [InlineData(EmployeeDocumentStatus.Verified, false, true, false)]
    [InlineData(EmployeeDocumentStatus.Verified, true, false, true)]
    [InlineData(EmployeeDocumentStatus.Waiting, true, true, true)]
    [InlineData(EmployeeDocumentStatus.Waiting, false, false, false)]
    public void Owner_deletes_waiting_or_rejected_and_an_admin_deletes_any(
        EmployeeDocumentStatus status,
        bool admin,
        bool self,
        bool expected
    ) => Assert.Equal(expected, CanDelete(status, admin, self));

    [Theory]
    [Trait("Req", "X-71")]
    [Trait("Req", "X-80")]
    [InlineData(CustomFieldType.Text, "  P1234567  ", "P1234567")]
    [InlineData(CustomFieldType.Number, " 12 ", "12")]
    [InlineData(CustomFieldType.Number, "-12.50", "-12.50")]
    [InlineData(CustomFieldType.Date, " 2027-01-05 ", "2027-01-05")]
    public void Values_are_trimmed_before_they_are_checked_and_stored(
        CustomFieldType type,
        string value,
        string stored
    )
    {
        var id = Guid.NewGuid();
        var (values, problems) = CheckFieldValues(
            [new(id, "Reference", type, true)],
            [new(id, value)]
        );

        Assert.Empty(problems);
        Assert.Equal(stored, values[id]);
    }

    [Theory]
    [Trait("Req", "X-71")]
    [InlineData(CustomFieldType.Text, "   ", "Reference is required.")]
    [InlineData(CustomFieldType.Text, "\t\r\n", "Reference is required.")]
    [InlineData(CustomFieldType.Text, null, "Reference is required.")]
    [InlineData(
        CustomFieldType.Number,
        "1,000",
        "Reference must be a number. Use . as the decimal separator."
    )]
    [InlineData(CustomFieldType.Date, "05/01/2027", "Reference must be a date (YYYY-MM-DD).")]
    public void A_mandatory_value_that_is_blank_or_malformed_is_refused_by_its_index(
        CustomFieldType type,
        string? value,
        string message
    )
    {
        var other = Guid.NewGuid();
        var id = Guid.NewGuid();
        var (values, problems) = CheckFieldValues(
            [new(other, "Issuer", CustomFieldType.Text, false), new(id, "Reference", type, true)],
            [new(other, "Office"), new(id, value)]
        );

        var problem = Assert.Single(problems);
        Assert.Equal((1, "value", message), (problem.Index, problem.Member, problem.Message));
        Assert.False(values.ContainsKey(id));
    }

    [Fact]
    [Trait("Req", "X-71")]
    public void A_blank_optional_value_is_dropped()
    {
        var id = Guid.NewGuid();
        var (values, problems) = CheckFieldValues(
            [new(id, "Notes", CustomFieldType.Text, false)],
            [new(id, "   ")]
        );

        Assert.Empty(problems);
        Assert.Empty(values);
    }

    [Fact]
    [Trait("Req", "X-71")]
    public void Unknown_and_repeated_fields_are_refused_and_a_missing_mandatory_field_is_named()
    {
        var id = Guid.NewGuid();
        var mandatory = Guid.NewGuid();
        var fields = new FieldDefinition[]
        {
            new(id, "Notes", CustomFieldType.Text, false),
            new(mandatory, "Number", CustomFieldType.Text, true),
        };

        var (_, problems) = CheckFieldValues(
            fields,
            [new(Guid.NewGuid(), "x"), new(id, "a"), new(id, "b"), new(null, "c")]
        );

        Assert.Equal(
            [
                (0, "documentTypeFieldId", "This field does not belong to the document type."),
                (2, "documentTypeFieldId", "Notes has more than one value."),
                (3, "documentTypeFieldId", "This field does not belong to the document type."),
                (-1, "value", "Number is required."),
            ],
            problems.Select(p => (p.Index, p.Member, p.Message))
        );
    }

    [Fact]
    [Trait("Req", "X-71")]
    public void A_text_value_longer_than_500_characters_is_refused()
    {
        var id = Guid.NewGuid();
        var (_, problems) = CheckFieldValues(
            [new(id, "Notes", CustomFieldType.Text, false)],
            [new(id, new string('a', FieldValueMaxLength + 1))]
        );

        Assert.Equal("Notes can be at most 500 characters.", Assert.Single(problems).Message);
    }
}
