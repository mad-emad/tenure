using System.Text.RegularExpressions;
using Npgsql;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Persistence;

/// <summary>
/// Each unique index and check constraint of 03-data-model.md refuses its bad row. Every case
/// changes one valid row of a <see cref="FullOrganization"/> (or copies it) in a transaction
/// that is rolled back, so the cases share one organization and never see each other's work.
/// </summary>
[Trait("Kind", "Integration")]
public sealed partial class ConstraintTests(TestHost host)
{
    // Tested on a database of its own, because the shared one drops it (TEST-11).
    internal const string OneRealOrganization = "ux_organizations_is_demo";

    private static readonly SemaphoreSlim GraphLock = new(1, 1);
    private static FullOrganization? _graph;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static TheoryData<string, string> Cases => BuildCases();

    [Theory]
    [MemberData(nameof(Cases))]
    [Trait("Req", "DM-170")]
    public async Task The_database_refuses_the_bad_row(string constraint, string sql)
    {
        var graph = await GraphAsync(host);
        await using var connection = new NpgsqlConnection(await TestDatabase.SharedAsync());
        await connection.OpenAsync(Ct);
        await using var transaction = await connection.BeginTransactionAsync(Ct);
        await using var command = new NpgsqlCommand(Fill(sql, graph.Ids), connection, transaction);

        var refused = await Assert.ThrowsAsync<PostgresException>(() =>
            command.ExecuteNonQueryAsync(Ct)
        );

        Assert.Equal(constraint, refused.ConstraintName);
        Assert.Equal(SqlState(constraint), refused.SqlState);
    }

    private static async Task<FullOrganization> GraphAsync(TestHost host)
    {
        await GraphLock.WaitAsync(Ct);
        try
        {
            // Built once for the class; every case rolls back, so no case changes it.
            return _graph ??= await FullOrganization.CreateAsync(
                await host.ApiAsync(),
                CancellationToken.None
            );
        }
        finally
        {
            GraphLock.Release();
        }
    }

    private static string SqlState(string constraint) =>
        constraint[..3] switch
        {
            "ck_" => PostgresErrorCodes.CheckViolation,
            "ux_" => PostgresErrorCodes.UniqueViolation,
            _ => PostgresErrorCodes.ForeignKeyViolation,
        };

    // "{table}" stands for the id of that table's row in the graph; "{new}" for a fresh id.
    private static string Fill(string sql, IReadOnlyDictionary<string, Guid> ids)
    {
        var fresh = Guid.NewGuid();
        return Placeholder()
            .Replace(sql, m =>
            {
                var name = m.Groups["name"].Value;
                return string.Equals(name, "new", StringComparison.Ordinal)
                    ? $"{fresh}"
                    : $"{ids[name]}";
            });
    }

    [GeneratedRegex(
        @"\{(?<name>[a-z_]+)\}",
        RegexOptions.ExplicitCapture,
        matchTimeoutMilliseconds: 1000
    )]
    private static partial Regex Placeholder();

    private static string Update(string table, string set) =>
        $"UPDATE {table} SET {set} WHERE id = '{{{table}}}';";

    // A copy of the table's graph row with a new id and the given changes.
    private static string Copy(string table, string set = "") =>
        $"CREATE TEMP TABLE twin_{table} AS SELECT * FROM {table} WHERE id = '{{{table}}}';"
        + $"UPDATE twin_{table} SET id = gen_random_uuid(){(set.Length > 0 ? ", " + set : "")};"
        + $"INSERT INTO {table} SELECT * FROM twin_{table};";

    // Names compare case-insensitively where the column has the ICU collation (DM-25).
    private static string CopyName(string table) => Copy(table, "name = upper(name)");

    /// <summary>The constraint each case expects, for the completeness test.</summary>
    internal static IEnumerable<string> CaseNames => AllCases().Select(c => c.Constraint);

    private static IEnumerable<(string Constraint, string Sql)> AllCases() =>
        StructureCases.Concat(AttendanceAndLeaveCases).Concat(RecordCases);

    private static TheoryData<string, string> BuildCases()
    {
        var cases = new TheoryData<string, string>();
        foreach (var (constraint, sql) in AllCases())
        {
            cases.Add(constraint, sql);
        }

        return cases;
    }

    private static readonly (string Constraint, string Sql)[] StructureCases =
    [
        ("ck_organizations_currency", Update("organizations", "currency = 'usd'")),
        ("ck_organizations_demo_changes_used", Update("organizations", "demo_changes_used = -1")),
        ("ck_organizations_demo_fields", Update("organizations", "is_demo = true")),
        (
            "ck_organizations_next_employee_number",
            Update("organizations", "next_employee_number = 0")
        ),
        (
            "ux_organizations_demo_start_key",
            Update(
                "organizations",
                "is_demo = true, demo_expires_at = now(), demo_admin_id = '{admin}', "
                    + "demo_team_lead_id = '{admin}', demo_contributor_id = '{admin}', demo_start_key = 'start-key'"
            ) + Copy("organizations")
        ),
        (
            "ck_accounts_compensation_permission_admin_only",
            Update("accounts", "has_compensation_permission = true")
        ),
        (
            "ck_accounts_user_name_is_email",
            Update("accounts", "user_name = 'someone@example.test'")
        ),
        (
            "ux_accounts_organization_id_normalized_email",
            Copy("accounts", "normalized_user_name = 'OTHER@EXAMPLE.TEST'")
        ),
        (
            "ux_accounts_organization_id_normalized_user_name",
            Copy("accounts", "normalized_email = 'OTHER@EXAMPLE.TEST'")
        ),
        (
            "ck_account_tokens_used_or_revoked",
            Update("account_tokens", "used_at = now(), revoked_at = now()")
        ),
        ("ux_account_tokens_token_hash", Copy("account_tokens", "used_at = now()")),
        (
            "ux_account_tokens_account_id_purpose_open",
            Copy("account_tokens", "token_hash = md5(token_hash)")
        ),
        ("ck_companies_parent_not_self", Update("companies", "parent_company_id = id")),
        ("ux_companies_organization_id_name", CopyName("companies")),
        ("ux_departments_organization_id_name", CopyName("departments")),
        ("ck_milestones_year", Update("milestones", "year = 1799")),
        ("ck_employees_manager_not_self", Update("employees", "reporting_manager_id = id")),
        ("ck_employees_end_fields", Update("employees", "end_date = joining_date")),
        (
            "ck_employees_end_after_joining",
            Update("employees", "end_date = joining_date - 1, end_reason = 'Resigned'")
        ),
        ("ux_employees_organization_id_employee_number", Copy("employees")),
        ("ck_comments_one_target", Update("comments", "company_id = '{companies}'")),
        ("ck_stored_files_size", Update("stored_files", "size_bytes = -1")),
        (
            "ux_stored_files_owner_kind_owner_id_single",
            Copy("stored_files", "storage_key = 'another-key'")
        ),
        (
            "ux_stored_files_storage_key_upload",
            Copy("stored_files", "owner_kind = 'ExpenseItemAttachment'")
        ),
    ];

    private static readonly (string Constraint, string Sql)[] AttendanceAndLeaveCases =
    [
        ("ck_shifts_shortfall_allowance", Update("shifts", "shortfall_allowance_minutes = 181")),
        ("ck_shifts_thresholds", Update("shifts", "half_day_minutes = 0")),
        ("ck_shifts_times_differ", Update("shifts", "end_time = start_time")),
        ("ck_shifts_working_days", Update("shifts", "working_days = '{7}'")),
        ("ux_shifts_organization_id_name", CopyName("shifts")),
        ("ck_holiday_sets_pay_multiplier", Update("holiday_sets", "pay_multiplier = 0.5")),
        ("ux_holiday_sets_organization_id_name", CopyName("holiday_sets")),
        ("ux_holidays_holiday_set_id_date", Copy("holidays")),
        ("ux_shift_assignments_employee_id_starts_on", Copy("shift_assignments")),
        ("ux_attendance_days_employee_id_date", Copy("attendance_days")),
        ("ux_attendance_punches_attendance_day_id_occurred_at", Copy("attendance_punches")),
        (
            "ck_attendance_corrections_decision",
            Update("attendance_corrections", "status = 'Approved'")
        ),
        (
            "ck_attendance_corrections_order",
            Update("attendance_corrections", "proposed_check_out = proposed_check_in")
        ),
        ("ux_attendance_corrections_employee_id_date_waiting", Copy("attendance_corrections")),
        ("ck_leave_policies_audience", Update("leave_policies", "audience_scope = 'Company'")),
        ("ck_leave_policies_carry_forward", Update("leave_policies", "carry_forward_days = -1")),
        // Without its IS NOT NULL term this check would pass on unknown; Postgres tests checks in
        // name order, so _carry_forward answers before _type_fields (D74).
        (
            "ck_leave_policies_carry_forward",
            Update("leave_policies", "carry_forward_days = 1, reset_frequency = NULL")
        ),
        ("ck_leave_policies_entitlement", Update("leave_policies", "entitlement_days = 400")),
        ("ck_leave_policies_type_fields", Update("leave_policies", "entitlement_days = NULL")),
        ("ck_leave_policies_validity", Update("leave_policies", "valid_until = valid_from - 1")),
        ("ck_leave_policies_waiting_period", Update("leave_policies", "waiting_period_value = -1")),
        ("ux_leave_policies_organization_id_name", CopyName("leave_policies")),
        (
            "ux_leave_balance_adjustments_employee_id_leave_policy_id",
            Copy("leave_balance_adjustments")
        ),
        ("ck_leave_requests_range", Update("leave_requests", "end_date = start_date - 1")),
        ("ck_leave_requests_state", Update("leave_requests", "status = 'Approved'")),
        (
            "ux_leave_request_days_leave_request_id_date_half",
            Copy("leave_request_days", "is_active = false")
        ),
        // A second request of the same person for the same half day (DM-53).
        (
            "ux_leave_request_days_employee_id_date_half_active",
            Copy("leave_requests").Replace("gen_random_uuid()", "'{new}'", StringComparison.Ordinal)
                + Copy("leave_request_days", "leave_request_id = '{new}'")
        ),
        // The composite key ux_leave_requests_id_employee_id is what this foreign key refers to.
        (
            "fk_leave_request_days_leave_requests_leave_request_id_employee_",
            Update("leave_request_days", "employee_id = '{admin}'")
        ),
    ];

    private static readonly (string Constraint, string Sql)[] RecordCases =
    [
        (
            "ck_pay_structures_basic_salary",
            "UPDATE pay_structures SET basic_salary = -1 WHERE employee_id = '{person}';"
        ),
        (
            "ck_pay_structure_components_calculation",
            Update("pay_structure_components", "amount = 0")
        ),
        // A NULL comparison is unknown and would pass a check without its IS NOT NULL term.
        (
            "ck_pay_structure_components_calculation",
            Update("pay_structure_components", "amount = NULL")
        ),
        (
            "ck_pay_structure_components_calculation",
            Update(
                "pay_structure_components",
                "calculation = 'Percentage', amount = NULL, percentage = NULL"
            )
        ),
        (
            "ux_pay_structure_components_employee_id_salary_component_id",
            Copy("pay_structure_components")
        ),
        ("ux_salary_components_organization_id_name", CopyName("salary_components")),
        ("ux_loan_types_organization_id_name", CopyName("loan_types")),
        ("ck_loans_amount", Update("loans", "amount = 0")),
        (
            "ck_loans_dates",
            Update(
                "loans",
                "status = 'Completed', decided_at = now(), paid_out_on = '2027-03-10', completed_on = '2027-03-09'"
            )
        ),
        // A completion date with no pay-out date; _dates answers before _state (D74).
        (
            "ck_loans_dates",
            Update(
                "loans",
                "status = 'Completed', decided_at = now(), paid_out_on = NULL, completed_on = '2027-03-09'"
            )
        ),
        ("ck_loans_state", Update("loans", "status = 'Approved'")),
        ("ux_expense_categories_organization_id_name", CopyName("expense_categories")),
        (
            "ux_expense_category_fields_expense_category_id_name",
            CopyName("expense_category_fields")
        ),
        ("ck_expense_requests_decision", Update("expense_requests", "status = 'Approved'")),
        (
            "ck_expense_requests_paid",
            Update("expense_requests", "status = 'Paid', decided_at = now()")
        ),
        ("ck_expense_items_amount", Update("expense_items", "amount = 0")),
        ("ux_expense_item_field_values_item_field", Copy("expense_item_field_values")),
        ("ux_asset_categories_organization_id_name", CopyName("asset_categories")),
        ("ux_asset_types_asset_category_id_name", CopyName("asset_types")),
        ("ck_assets_holder_matches_status", Update("assets", "status = 'Assigned'")),
        ("ck_assets_warranty", Update("assets", "warranty_expires_on = purchased_on - 1")),
        ("ux_assets_organization_id_tag", Copy("assets")),
        ("ux_document_folders_organization_id_kind_name", CopyName("document_folders")),
        ("ux_document_types_organization_id_name", CopyName("document_types")),
        ("ux_document_type_fields_document_type_id_name", CopyName("document_type_fields")),
        ("ck_employee_documents_decision", Update("employee_documents", "status = 'Verified'")),
        (
            "ck_employee_documents_rejection",
            Update("employee_documents", "rejection_reason = 'Unreadable'")
        ),
        ("ux_employee_documents_employee_id_document_type_id_waiting", Copy("employee_documents")),
        (
            "ux_employee_document_field_values_document_field",
            Copy("employee_document_field_values")
        ),
        (
            "ux_candidates_hired_employee_id",
            Update("candidates", "hired_employee_id = '{person}'") + Copy("candidates")
        ),
        ("ck_candidate_tasks_dates", Update("candidate_tasks", "ends_on = starts_on - 1")),
        ("ck_job_offers_basic_salary", Update("job_offers", "basic_salary = -1")),
        ("ck_job_offers_state", Update("job_offers", "status = 'Released'")),
        ("ux_job_offers_candidate_id", Copy("job_offers")),
        ("ck_exit_requests_decision", Update("exit_requests", "status = 'Approved'")),
        ("ux_exit_requests_employee_id_waiting", Copy("exit_requests")),
        ("ck_announcements_audience", Update("announcements", "audience_scope = 'Company'")),
        (
            "ck_announcement_comments_parent_not_self",
            Update("announcement_comments", "parent_comment_id = id")
        ),
        ("ck_praises_not_self", Update("praises", "recipient_id = giver_id")),
    ];
}
