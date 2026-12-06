using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Tenure.Api.Common.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261206222912_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder
            .AlterDatabase()
            .Annotation(
                "Npgsql:CollationDefinition:case_insensitive",
                "und-u-ks-level2,und-u-ks-level2,icu,False"
            )
            .Annotation("Npgsql:CollationSchemasResolved", true);

        migrationBuilder.CreateTable(
            name: "data_protection_keys",
            columns: table => new
            {
                id = table
                    .Column<int>(type: "integer", nullable: false)
                    .Annotation(
                        "Npgsql:ValueGenerationStrategy",
                        NpgsqlValueGenerationStrategy.IdentityByDefaultColumn
                    ),
                friendly_name = table.Column<string>(type: "text", nullable: true),
                xml = table.Column<string>(type: "text", nullable: true),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_data_protection_keys", x => x.id);
            }
        );

        migrationBuilder.CreateTable(
            name: "organizations",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(
                    type: "character varying(100)",
                    maxLength: 100,
                    nullable: false
                ),
                time_zone = table.Column<string>(
                    type: "character varying(64)",
                    maxLength: 64,
                    nullable: false
                ),
                currency = table.Column<string>(
                    type: "character(3)",
                    fixedLength: true,
                    maxLength: 3,
                    nullable: false
                ),
                employee_number_prefix = table.Column<string>(
                    type: "character varying(10)",
                    maxLength: 10,
                    nullable: false,
                    defaultValue: "EMP-"
                ),
                next_employee_number = table.Column<int>(
                    type: "integer",
                    nullable: false,
                    defaultValue: 1
                ),
                hero_text = table.Column<string>(
                    type: "character varying(2000)",
                    maxLength: 2000,
                    nullable: false,
                    defaultValue: ""
                ),
                mission_text = table.Column<string>(
                    type: "character varying(4000)",
                    maxLength: 4000,
                    nullable: false,
                    defaultValue: ""
                ),
                values_text = table.Column<string>(
                    type: "character varying(4000)",
                    maxLength: 4000,
                    nullable: false,
                    defaultValue: ""
                ),
                is_demo = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                demo_expires_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: true
                ),
                demo_admin_id = table.Column<Guid>(type: "uuid", nullable: true),
                demo_team_lead_id = table.Column<Guid>(type: "uuid", nullable: true),
                demo_contributor_id = table.Column<Guid>(type: "uuid", nullable: true),
                demo_changes_used = table.Column<int>(
                    type: "integer",
                    nullable: false,
                    defaultValue: 0
                ),
                demo_start_key = table.Column<string>(
                    type: "character varying(64)",
                    maxLength: 64,
                    nullable: true
                ),
                created_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: false
                ),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
                updated_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: false
                ),
                updated_by = table.Column<Guid>(type: "uuid", nullable: true),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_organizations", x => x.id);
                table.CheckConstraint("ck_organizations_currency", "currency ~ '^[A-Z]{3}$'");
                table.CheckConstraint(
                    "ck_organizations_demo_changes_used",
                    "demo_changes_used >= 0"
                );
                table.CheckConstraint(
                    "ck_organizations_demo_fields",
                    "(is_demo AND demo_expires_at IS NOT NULL AND demo_admin_id IS NOT NULL AND demo_team_lead_id IS NOT NULL AND demo_contributor_id IS NOT NULL) OR (NOT is_demo AND demo_expires_at IS NULL AND demo_admin_id IS NULL AND demo_team_lead_id IS NULL AND demo_contributor_id IS NULL AND demo_start_key IS NULL)"
                );
                table.CheckConstraint(
                    "ck_organizations_next_employee_number",
                    "next_employee_number >= 1"
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "audit_events",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                occurred_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: false
                ),
                actor_id = table.Column<Guid>(type: "uuid", nullable: true),
                actor_name = table.Column<string>(
                    type: "character varying(100)",
                    maxLength: 100,
                    nullable: false
                ),
                action = table.Column<string>(
                    type: "character varying(64)",
                    maxLength: 64,
                    nullable: false
                ),
                entity_type = table.Column<string>(
                    type: "character varying(64)",
                    maxLength: 64,
                    nullable: false
                ),
                entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                entity_label = table.Column<string>(
                    type: "character varying(200)",
                    maxLength: 200,
                    nullable: false
                ),
                changes = table.Column<string>(type: "jsonb", nullable: true),
                note = table.Column<string>(
                    type: "character varying(2000)",
                    maxLength: 2000,
                    nullable: false,
                    defaultValue: ""
                ),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_audit_events", x => x.id);
                table.ForeignKey(
                    name: "fk_audit_events_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "companies",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(
                    type: "character varying(100)",
                    maxLength: 100,
                    nullable: false,
                    collation: "case_insensitive"
                ),
                legal_name = table.Column<string>(
                    type: "character varying(200)",
                    maxLength: 200,
                    nullable: false,
                    defaultValue: ""
                ),
                registration_number = table.Column<string>(
                    type: "character varying(100)",
                    maxLength: 100,
                    nullable: false,
                    defaultValue: ""
                ),
                parent_company_id = table.Column<Guid>(type: "uuid", nullable: true),
                established_on = table.Column<DateOnly>(type: "date", nullable: true),
                business_type = table.Column<string>(
                    type: "character varying(100)",
                    maxLength: 100,
                    nullable: false,
                    defaultValue: ""
                ),
                sector = table.Column<string>(
                    type: "character varying(100)",
                    maxLength: 100,
                    nullable: false,
                    defaultValue: ""
                ),
                business_description = table.Column<string>(
                    type: "character varying(500)",
                    maxLength: 500,
                    nullable: false,
                    defaultValue: ""
                ),
                country = table.Column<string>(
                    type: "character varying(100)",
                    maxLength: 100,
                    nullable: false,
                    defaultValue: ""
                ),
                region = table.Column<string>(
                    type: "character varying(100)",
                    maxLength: 100,
                    nullable: false,
                    defaultValue: ""
                ),
                city = table.Column<string>(
                    type: "character varying(100)",
                    maxLength: 100,
                    nullable: false,
                    defaultValue: ""
                ),
                address = table.Column<string>(
                    type: "character varying(200)",
                    maxLength: 200,
                    nullable: false,
                    defaultValue: ""
                ),
                postal_code = table.Column<string>(
                    type: "character varying(20)",
                    maxLength: 20,
                    nullable: false,
                    defaultValue: ""
                ),
                created_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: false
                ),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
                updated_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: false
                ),
                updated_by = table.Column<Guid>(type: "uuid", nullable: true),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_companies", x => x.id);
                table.CheckConstraint("ck_companies_parent_not_self", "parent_company_id <> id");
                table.ForeignKey(
                    name: "fk_companies_companies_parent_company_id",
                    column: x => x.parent_company_id,
                    principalTable: "companies",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_companies_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "stored_files",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                owner_kind = table.Column<string>(
                    type: "character varying(48)",
                    maxLength: 48,
                    nullable: false
                ),
                owner_id = table.Column<Guid>(type: "uuid", nullable: false),
                file_name = table.Column<string>(
                    type: "character varying(255)",
                    maxLength: 255,
                    nullable: false
                ),
                content_type = table.Column<string>(
                    type: "character varying(100)",
                    maxLength: 100,
                    nullable: false
                ),
                size_bytes = table.Column<long>(type: "bigint", nullable: false),
                storage_key = table.Column<string>(
                    type: "character varying(300)",
                    maxLength: 300,
                    nullable: false
                ),
                is_sample = table.Column<bool>(type: "boolean", nullable: false),
                created_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: false
                ),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_stored_files", x => x.id);
                table.CheckConstraint("ck_stored_files_size", "size_bytes >= 0");
                table.ForeignKey(
                    name: "fk_stored_files_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "employees",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                employee_number = table.Column<string>(
                    type: "character varying(30)",
                    maxLength: 30,
                    nullable: false
                ),
                name = table.Column<string>(
                    type: "character varying(100)",
                    maxLength: 100,
                    nullable: false
                ),
                company_id = table.Column<Guid>(type: "uuid", nullable: false),
                reporting_manager_id = table.Column<Guid>(type: "uuid", nullable: true),
                job_title = table.Column<string>(
                    type: "character varying(100)",
                    maxLength: 100,
                    nullable: false,
                    defaultValue: ""
                ),
                joining_date = table.Column<DateOnly>(type: "date", nullable: false),
                end_date = table.Column<DateOnly>(type: "date", nullable: true),
                end_reason = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: true
                ),
                created_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: false
                ),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
                updated_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: false
                ),
                updated_by = table.Column<Guid>(type: "uuid", nullable: true),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_employees", x => x.id);
                table.CheckConstraint(
                    "ck_employees_end_after_joining",
                    "end_date IS NULL OR end_date >= joining_date"
                );
                table.CheckConstraint(
                    "ck_employees_end_fields",
                    "(end_date IS NULL) = (end_reason IS NULL)"
                );
                table.CheckConstraint(
                    "ck_employees_manager_not_self",
                    "reporting_manager_id <> id"
                );
                table.ForeignKey(
                    name: "fk_employees_companies_company_id",
                    column: x => x.company_id,
                    principalTable: "companies",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_employees_employees_reporting_manager_id",
                    column: x => x.reporting_manager_id,
                    principalTable: "employees",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_employees_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "accounts",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                kind = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false,
                    defaultValue: "Employee"
                ),
                has_compensation_permission = table.Column<bool>(
                    type: "boolean",
                    nullable: false,
                    defaultValue: false
                ),
                activated_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: true
                ),
                access_suspended_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: true
                ),
                created_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: false
                ),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
                updated_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: false
                ),
                updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                user_name = table.Column<string>(
                    type: "character varying(256)",
                    maxLength: 256,
                    nullable: false
                ),
                normalized_user_name = table.Column<string>(
                    type: "character varying(256)",
                    maxLength: 256,
                    nullable: false
                ),
                email = table.Column<string>(
                    type: "character varying(256)",
                    maxLength: 256,
                    nullable: false
                ),
                normalized_email = table.Column<string>(
                    type: "character varying(256)",
                    maxLength: 256,
                    nullable: false
                ),
                email_confirmed = table.Column<bool>(
                    type: "boolean",
                    nullable: false,
                    defaultValue: false
                ),
                password_hash = table.Column<string>(type: "text", nullable: true),
                security_stamp = table.Column<string>(type: "text", nullable: false),
                concurrency_stamp = table.Column<string>(type: "text", nullable: false),
                phone_number = table.Column<string>(type: "text", nullable: true),
                phone_number_confirmed = table.Column<bool>(type: "boolean", nullable: false),
                two_factor_enabled = table.Column<bool>(type: "boolean", nullable: false),
                lockout_end = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: true
                ),
                lockout_enabled = table.Column<bool>(
                    type: "boolean",
                    nullable: false,
                    defaultValue: true
                ),
                access_failed_count = table.Column<int>(
                    type: "integer",
                    nullable: false,
                    defaultValue: 0
                ),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_accounts", x => x.id);
                table.CheckConstraint(
                    "ck_accounts_compensation_permission_admin_only",
                    "NOT has_compensation_permission OR kind = 'Admin'"
                );
                table.CheckConstraint("ck_accounts_user_name_is_email", "user_name = email");
                table.ForeignKey(
                    name: "fk_accounts_employees_id",
                    column: x => x.id,
                    principalTable: "employees",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
                table.ForeignKey(
                    name: "fk_accounts_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "notifications",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: false
                ),
                recipient_id = table.Column<Guid>(type: "uuid", nullable: false),
                type = table.Column<string>(
                    type: "character varying(48)",
                    maxLength: 48,
                    nullable: false
                ),
                entity_type = table.Column<string>(
                    type: "character varying(64)",
                    maxLength: 64,
                    nullable: false
                ),
                entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                actor_id = table.Column<Guid>(type: "uuid", nullable: true),
                display_values = table.Column<string>(
                    type: "jsonb",
                    nullable: false,
                    defaultValueSql: "'{}'::jsonb"
                ),
                read_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: true
                ),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_notifications", x => x.id);
                table.ForeignKey(
                    name: "fk_notifications_employees_recipient_id",
                    column: x => x.recipient_id,
                    principalTable: "employees",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
                table.ForeignKey(
                    name: "fk_notifications_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "account_tokens",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                account_id = table.Column<Guid>(type: "uuid", nullable: false),
                purpose = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false
                ),
                token_hash = table.Column<string>(
                    type: "character varying(64)",
                    maxLength: 64,
                    nullable: false
                ),
                expires_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: false
                ),
                used_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: true
                ),
                revoked_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: true
                ),
                created_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: false
                ),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
                updated_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: false
                ),
                updated_by = table.Column<Guid>(type: "uuid", nullable: true),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_account_tokens", x => x.id);
                table.CheckConstraint(
                    "ck_account_tokens_used_or_revoked",
                    "used_at IS NULL OR revoked_at IS NULL"
                );
                table.ForeignKey(
                    name: "fk_account_tokens_accounts_account_id",
                    column: x => x.account_id,
                    principalTable: "accounts",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
                table.ForeignKey(
                    name: "fk_account_tokens_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "sign_in_events",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                account_id = table.Column<Guid>(type: "uuid", nullable: false),
                occurred_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: false
                ),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_sign_in_events", x => x.id);
                table.ForeignKey(
                    name: "fk_sign_in_events_accounts_account_id",
                    column: x => x.account_id,
                    principalTable: "accounts",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
                table.ForeignKey(
                    name: "fk_sign_in_events_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateIndex(
            name: "ix_account_tokens_organization_id",
            table: "account_tokens",
            column: "organization_id"
        );

        migrationBuilder.CreateIndex(
            name: "ux_account_tokens_account_id_purpose_open",
            table: "account_tokens",
            columns: new[] { "account_id", "purpose" },
            unique: true,
            filter: "used_at IS NULL AND revoked_at IS NULL"
        );

        migrationBuilder.CreateIndex(
            name: "ux_account_tokens_token_hash",
            table: "account_tokens",
            column: "token_hash",
            unique: true
        );

        migrationBuilder.CreateIndex(
            name: "ux_accounts_organization_id_normalized_email",
            table: "accounts",
            columns: new[] { "organization_id", "normalized_email" },
            unique: true
        );

        migrationBuilder.CreateIndex(
            name: "ux_accounts_organization_id_normalized_user_name",
            table: "accounts",
            columns: new[] { "organization_id", "normalized_user_name" },
            unique: true
        );

        migrationBuilder.CreateIndex(
            name: "ix_audit_events_entity",
            table: "audit_events",
            columns: new[] { "organization_id", "entity_type", "entity_id", "occurred_at" },
            descending: new[] { false, false, false, true }
        );

        migrationBuilder.CreateIndex(
            name: "ix_audit_events_organization_id_occurred_at",
            table: "audit_events",
            columns: new[] { "organization_id", "occurred_at" },
            descending: new[] { false, true }
        );

        migrationBuilder.CreateIndex(
            name: "ix_companies_parent_company_id",
            table: "companies",
            column: "parent_company_id"
        );

        migrationBuilder.CreateIndex(
            name: "ux_companies_organization_id_name",
            table: "companies",
            columns: new[] { "organization_id", "name" },
            unique: true
        );

        migrationBuilder.CreateIndex(
            name: "ix_employees_company_id",
            table: "employees",
            column: "company_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_employees_organization_id_name",
            table: "employees",
            columns: new[] { "organization_id", "name" }
        );

        migrationBuilder.CreateIndex(
            name: "ix_employees_reporting_manager_id",
            table: "employees",
            column: "reporting_manager_id"
        );

        migrationBuilder.CreateIndex(
            name: "ux_employees_organization_id_employee_number",
            table: "employees",
            columns: new[] { "organization_id", "employee_number" },
            unique: true
        );

        migrationBuilder.CreateIndex(
            name: "ix_notifications_organization_id",
            table: "notifications",
            column: "organization_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_notifications_recipient_id_created_at",
            table: "notifications",
            columns: new[] { "recipient_id", "created_at" },
            descending: new[] { false, true }
        );

        migrationBuilder.CreateIndex(
            name: "ix_notifications_recipient_id_unread",
            table: "notifications",
            column: "recipient_id",
            filter: "read_at IS NULL"
        );

        migrationBuilder.CreateIndex(
            name: "ix_organizations_demo_expires_at",
            table: "organizations",
            column: "demo_expires_at",
            filter: "is_demo"
        );

        migrationBuilder.CreateIndex(
            name: "ux_organizations_demo_start_key",
            table: "organizations",
            column: "demo_start_key",
            unique: true,
            filter: "demo_start_key IS NOT NULL"
        );

        migrationBuilder.CreateIndex(
            name: "ux_organizations_is_demo",
            table: "organizations",
            column: "is_demo",
            unique: true,
            filter: "NOT is_demo"
        );

        migrationBuilder.CreateIndex(
            name: "ix_sign_in_events_account_id_occurred_at",
            table: "sign_in_events",
            columns: new[] { "account_id", "occurred_at" },
            descending: new[] { false, true }
        );

        migrationBuilder.CreateIndex(
            name: "ix_sign_in_events_organization_id_occurred_at",
            table: "sign_in_events",
            columns: new[] { "organization_id", "occurred_at" },
            descending: new[] { false, true }
        );

        migrationBuilder.CreateIndex(
            name: "ix_stored_files_organization_id_owner_kind_owner_id",
            table: "stored_files",
            columns: new[] { "organization_id", "owner_kind", "owner_id" }
        );

        migrationBuilder.CreateIndex(
            name: "ux_stored_files_owner_kind_owner_id_single",
            table: "stored_files",
            columns: new[] { "owner_kind", "owner_id" },
            unique: true,
            filter: "owner_kind IN ('OrganizationLogo','OrganizationHeroImage','MilestoneImage','BoardMemberPicture','CompanyLogo','EmployeePicture','EmployeeDocumentFile')"
        );

        migrationBuilder.CreateIndex(
            name: "ux_stored_files_storage_key_upload",
            table: "stored_files",
            column: "storage_key",
            unique: true,
            filter: "NOT is_sample"
        );
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "account_tokens");

        migrationBuilder.DropTable(name: "audit_events");

        migrationBuilder.DropTable(name: "data_protection_keys");

        migrationBuilder.DropTable(name: "notifications");

        migrationBuilder.DropTable(name: "sign_in_events");

        migrationBuilder.DropTable(name: "stored_files");

        migrationBuilder.DropTable(name: "accounts");

        migrationBuilder.DropTable(name: "employees");

        migrationBuilder.DropTable(name: "companies");

        migrationBuilder.DropTable(name: "organizations");

        migrationBuilder
            .AlterDatabase()
            .OldAnnotation(
                "Npgsql:CollationDefinition:case_insensitive",
                "und-u-ks-level2,und-u-ks-level2,icu,False"
            )
            .OldAnnotation("Npgsql:CollationSchemasResolved", true);
    }
}
