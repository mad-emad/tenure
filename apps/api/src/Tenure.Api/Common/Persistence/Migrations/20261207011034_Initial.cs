using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Tenure.Api.Common.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261207011034_Initial : Migration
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
            name: "asset_categories",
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
                description = table.Column<string>(
                    type: "character varying(500)",
                    maxLength: 500,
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
                table.PrimaryKey("pk_asset_categories", x => x.id);
                table.ForeignKey(
                    name: "fk_asset_categories_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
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
            name: "board_members",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(
                    type: "character varying(150)",
                    maxLength: 150,
                    nullable: false
                ),
                role = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false,
                    defaultValue: "Member"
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
                table.PrimaryKey("pk_board_members", x => x.id);
                table.ForeignKey(
                    name: "fk_board_members_organizations_organization_id",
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
            name: "departments",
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
                description = table.Column<string>(
                    type: "character varying(500)",
                    maxLength: 500,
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
                table.PrimaryKey("pk_departments", x => x.id);
                table.ForeignKey(
                    name: "fk_departments_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "document_folders",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                kind = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false
                ),
                name = table.Column<string>(
                    type: "character varying(100)",
                    maxLength: 100,
                    nullable: false,
                    collation: "case_insensitive"
                ),
                description = table.Column<string>(
                    type: "character varying(500)",
                    maxLength: 500,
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
                table.PrimaryKey("pk_document_folders", x => x.id);
                table.ForeignKey(
                    name: "fk_document_folders_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "expense_categories",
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
                description = table.Column<string>(
                    type: "character varying(500)",
                    maxLength: 500,
                    nullable: false,
                    defaultValue: ""
                ),
                icon = table.Column<string>(
                    type: "character varying(50)",
                    maxLength: 50,
                    nullable: false,
                    defaultValue: ""
                ),
                color = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false,
                    defaultValue: "Blue"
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
                table.PrimaryKey("pk_expense_categories", x => x.id);
                table.ForeignKey(
                    name: "fk_expense_categories_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "holiday_sets",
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
                description = table.Column<string>(
                    type: "character varying(500)",
                    maxLength: 500,
                    nullable: false,
                    defaultValue: ""
                ),
                pay_multiplier = table.Column<decimal>(
                    type: "numeric(4,2)",
                    precision: 4,
                    scale: 2,
                    nullable: false,
                    defaultValue: 1m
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
                table.PrimaryKey("pk_holiday_sets", x => x.id);
                table.CheckConstraint(
                    "ck_holiday_sets_pay_multiplier",
                    "pay_multiplier BETWEEN 1 AND 10"
                );
                table.ForeignKey(
                    name: "fk_holiday_sets_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "leave_policies",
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
                description = table.Column<string>(
                    type: "character varying(500)",
                    maxLength: 500,
                    nullable: false,
                    defaultValue: ""
                ),
                color = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false,
                    defaultValue: "Blue"
                ),
                type = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false
                ),
                entitlement_days = table.Column<decimal>(
                    type: "numeric(5,2)",
                    precision: 5,
                    scale: 2,
                    nullable: true
                ),
                accrual_frequency = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: true
                ),
                grant_timing = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: true
                ),
                reset_frequency = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: true
                ),
                carry_forward_days = table.Column<decimal>(
                    type: "numeric(5,2)",
                    precision: 5,
                    scale: 2,
                    nullable: true
                ),
                waiting_period_value = table.Column<int>(
                    type: "integer",
                    nullable: false,
                    defaultValue: 0
                ),
                waiting_period_unit = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false,
                    defaultValue: "Days"
                ),
                valid_from = table.Column<DateOnly>(type: "date", nullable: false),
                valid_until = table.Column<DateOnly>(type: "date", nullable: true),
                audience_scope = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false,
                    defaultValue: "Everyone"
                ),
                audience_ids = table.Column<Guid[]>(
                    type: "uuid[]",
                    nullable: false,
                    defaultValueSql: "'{}'"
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
                table.PrimaryKey("pk_leave_policies", x => x.id);
                table.CheckConstraint(
                    "ck_leave_policies_audience",
                    "(audience_scope = 'Everyone') = (cardinality(audience_ids) = 0)"
                );
                table.CheckConstraint(
                    "ck_leave_policies_carry_forward",
                    "carry_forward_days IS NULL OR (carry_forward_days >= 0 AND reset_frequency IS NOT NULL AND reset_frequency = 'Yearly')"
                );
                table.CheckConstraint(
                    "ck_leave_policies_entitlement",
                    "entitlement_days IS NULL OR (entitlement_days > 0 AND entitlement_days <= 366)"
                );
                table.CheckConstraint(
                    "ck_leave_policies_type_fields",
                    "(type = 'Paid' AND entitlement_days IS NOT NULL AND accrual_frequency IS NOT NULL AND grant_timing IS NOT NULL AND reset_frequency IS NOT NULL) OR (type = 'Unpaid' AND entitlement_days IS NULL AND accrual_frequency IS NULL AND grant_timing IS NULL AND reset_frequency IS NULL AND carry_forward_days IS NULL)"
                );
                table.CheckConstraint(
                    "ck_leave_policies_validity",
                    "valid_until IS NULL OR valid_until >= valid_from"
                );
                table.CheckConstraint(
                    "ck_leave_policies_waiting_period",
                    "waiting_period_value >= 0"
                );
                table.ForeignKey(
                    name: "fk_leave_policies_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "loan_types",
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
                description = table.Column<string>(
                    type: "character varying(500)",
                    maxLength: 500,
                    nullable: false,
                    defaultValue: ""
                ),
                is_active = table.Column<bool>(
                    type: "boolean",
                    nullable: false,
                    defaultValue: true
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
                table.PrimaryKey("pk_loan_types", x => x.id);
                table.ForeignKey(
                    name: "fk_loan_types_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "milestones",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                year = table.Column<int>(type: "integer", nullable: false),
                title = table.Column<string>(
                    type: "character varying(200)",
                    maxLength: 200,
                    nullable: false
                ),
                description = table.Column<string>(
                    type: "character varying(2000)",
                    maxLength: 2000,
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
                table.PrimaryKey("pk_milestones", x => x.id);
                table.CheckConstraint("ck_milestones_year", "year BETWEEN 1800 AND 2200");
                table.ForeignKey(
                    name: "fk_milestones_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "salary_components",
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
                description = table.Column<string>(
                    type: "character varying(500)",
                    maxLength: 500,
                    nullable: false,
                    defaultValue: ""
                ),
                kind = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false
                ),
                is_active = table.Column<bool>(
                    type: "boolean",
                    nullable: false,
                    defaultValue: true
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
                table.PrimaryKey("pk_salary_components", x => x.id);
                table.ForeignKey(
                    name: "fk_salary_components_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "shifts",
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
                description = table.Column<string>(
                    type: "character varying(500)",
                    maxLength: 500,
                    nullable: false,
                    defaultValue: ""
                ),
                color = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false,
                    defaultValue: "Blue"
                ),
                start_time = table.Column<TimeOnly>(
                    type: "time without time zone",
                    nullable: false
                ),
                end_time = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                full_day_minutes = table.Column<int>(type: "integer", nullable: false),
                half_day_minutes = table.Column<int>(type: "integer", nullable: false),
                shortfall_allowance_minutes = table.Column<int>(
                    type: "integer",
                    nullable: false,
                    defaultValue: 0
                ),
                working_days = table.Column<int[]>(
                    type: "integer[]",
                    nullable: false,
                    defaultValueSql: "'{1,2,3,4,5}'"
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
                table.PrimaryKey("pk_shifts", x => x.id);
                table.CheckConstraint(
                    "ck_shifts_shortfall_allowance",
                    "shortfall_allowance_minutes BETWEEN 0 AND 180 AND shortfall_allowance_minutes < full_day_minutes"
                );
                table.CheckConstraint(
                    "ck_shifts_thresholds",
                    "half_day_minutes > 0 AND half_day_minutes <= full_day_minutes AND full_day_minutes <= 1440"
                );
                table.CheckConstraint("ck_shifts_times_differ", "start_time <> end_time");
                table.CheckConstraint(
                    "ck_shifts_working_days",
                    "cardinality(working_days) >= 1 AND working_days <@ '{0,1,2,3,4,5,6}'"
                );
                table.ForeignKey(
                    name: "fk_shifts_organizations_organization_id",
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
            name: "asset_types",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                asset_category_id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(
                    type: "character varying(100)",
                    maxLength: 100,
                    nullable: false,
                    collation: "case_insensitive"
                ),
                description = table.Column<string>(
                    type: "character varying(500)",
                    maxLength: 500,
                    nullable: false,
                    defaultValue: ""
                ),
                icon = table.Column<string>(
                    type: "character varying(50)",
                    maxLength: 50,
                    nullable: false,
                    defaultValue: ""
                ),
                color = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false,
                    defaultValue: "Blue"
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
                table.PrimaryKey("pk_asset_types", x => x.id);
                table.ForeignKey(
                    name: "fk_asset_types_asset_categories_asset_category_id",
                    column: x => x.asset_category_id,
                    principalTable: "asset_categories",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_asset_types_organizations_organization_id",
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
                department_id = table.Column<Guid>(type: "uuid", nullable: true),
                reporting_manager_id = table.Column<Guid>(type: "uuid", nullable: true),
                job_title = table.Column<string>(
                    type: "character varying(100)",
                    maxLength: 100,
                    nullable: false,
                    defaultValue: ""
                ),
                work_type = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false,
                    defaultValue: "Permanent"
                ),
                time_type = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false,
                    defaultValue: "FullTime"
                ),
                work_location = table.Column<string>(
                    type: "character varying(100)",
                    maxLength: 100,
                    nullable: false,
                    defaultValue: ""
                ),
                joining_date = table.Column<DateOnly>(type: "date", nullable: false),
                notice_period = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false,
                    defaultValue: "None"
                ),
                end_date = table.Column<DateOnly>(type: "date", nullable: true),
                end_reason = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: true
                ),
                gender = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: true
                ),
                date_of_birth = table.Column<DateOnly>(type: "date", nullable: true),
                nationality = table.Column<string>(
                    type: "character varying(100)",
                    maxLength: 100,
                    nullable: false,
                    defaultValue: ""
                ),
                marital_status = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: true
                ),
                personal_email = table.Column<string>(
                    type: "character varying(256)",
                    maxLength: 256,
                    nullable: false,
                    defaultValue: ""
                ),
                phone = table.Column<string>(
                    type: "character varying(30)",
                    maxLength: 30,
                    nullable: false,
                    defaultValue: ""
                ),
                address = table.Column<string>(
                    type: "character varying(200)",
                    maxLength: 200,
                    nullable: false,
                    defaultValue: ""
                ),
                emergency_contact_name = table.Column<string>(
                    type: "character varying(100)",
                    maxLength: 100,
                    nullable: false,
                    defaultValue: ""
                ),
                emergency_contact_phone = table.Column<string>(
                    type: "character varying(30)",
                    maxLength: 30,
                    nullable: false,
                    defaultValue: ""
                ),
                emergency_contact_relation = table.Column<string>(
                    type: "character varying(100)",
                    maxLength: 100,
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
                    name: "fk_employees_departments_department_id",
                    column: x => x.department_id,
                    principalTable: "departments",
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
            name: "document_types",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                document_folder_id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(
                    type: "character varying(100)",
                    maxLength: 100,
                    nullable: false,
                    collation: "case_insensitive"
                ),
                description = table.Column<string>(
                    type: "character varying(500)",
                    maxLength: 500,
                    nullable: false,
                    defaultValue: ""
                ),
                is_mandatory = table.Column<bool>(
                    type: "boolean",
                    nullable: false,
                    defaultValue: false
                ),
                requires_file = table.Column<bool>(
                    type: "boolean",
                    nullable: false,
                    defaultValue: true
                ),
                requires_verification = table.Column<bool>(
                    type: "boolean",
                    nullable: false,
                    defaultValue: true
                ),
                has_expiry = table.Column<bool>(
                    type: "boolean",
                    nullable: false,
                    defaultValue: false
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
                table.PrimaryKey("pk_document_types", x => x.id);
                table.ForeignKey(
                    name: "fk_document_types_document_folders_document_folder_id",
                    column: x => x.document_folder_id,
                    principalTable: "document_folders",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_document_types_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "organization_documents",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                document_folder_id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(
                    type: "character varying(200)",
                    maxLength: 200,
                    nullable: false
                ),
                description = table.Column<string>(
                    type: "character varying(1000)",
                    maxLength: 1000,
                    nullable: false,
                    defaultValue: ""
                ),
                expires_on = table.Column<DateOnly>(type: "date", nullable: true),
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
                table.PrimaryKey("pk_organization_documents", x => x.id);
                table.ForeignKey(
                    name: "fk_organization_documents_document_folders_document_folder_id",
                    column: x => x.document_folder_id,
                    principalTable: "document_folders",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_organization_documents_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "expense_category_fields",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                expense_category_id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(
                    type: "character varying(100)",
                    maxLength: 100,
                    nullable: false,
                    collation: "case_insensitive"
                ),
                field_type = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false
                ),
                is_mandatory = table.Column<bool>(
                    type: "boolean",
                    nullable: false,
                    defaultValue: false
                ),
                position = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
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
                table.PrimaryKey("pk_expense_category_fields", x => x.id);
                table.ForeignKey(
                    name: "fk_expense_category_fields_expense_categories_expense_category_",
                    column: x => x.expense_category_id,
                    principalTable: "expense_categories",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
                table.ForeignKey(
                    name: "fk_expense_category_fields_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "holidays",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                holiday_set_id = table.Column<Guid>(type: "uuid", nullable: false),
                date = table.Column<DateOnly>(type: "date", nullable: false),
                name = table.Column<string>(
                    type: "character varying(100)",
                    maxLength: 100,
                    nullable: false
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
                table.PrimaryKey("pk_holidays", x => x.id);
                table.ForeignKey(
                    name: "fk_holidays_holiday_sets_holiday_set_id",
                    column: x => x.holiday_set_id,
                    principalTable: "holiday_sets",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
                table.ForeignKey(
                    name: "fk_holidays_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "shift_holiday_sets",
            columns: table => new
            {
                shift_id = table.Column<Guid>(type: "uuid", nullable: false),
                holiday_set_id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: false
                ),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_shift_holiday_sets", x => new
                {
                    x.shift_id,
                    x.holiday_set_id,
                });
                table.ForeignKey(
                    name: "fk_shift_holiday_sets_holiday_sets_holiday_set_id",
                    column: x => x.holiday_set_id,
                    principalTable: "holiday_sets",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_shift_holiday_sets_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
                table.ForeignKey(
                    name: "fk_shift_holiday_sets_shifts_shift_id",
                    column: x => x.shift_id,
                    principalTable: "shifts",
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
            name: "announcements",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                author_id = table.Column<Guid>(type: "uuid", nullable: false),
                title = table.Column<string>(
                    type: "character varying(200)",
                    maxLength: 200,
                    nullable: false
                ),
                body = table.Column<string>(
                    type: "character varying(5000)",
                    maxLength: 5000,
                    nullable: false
                ),
                audience_scope = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false,
                    defaultValue: "Everyone"
                ),
                audience_ids = table.Column<Guid[]>(
                    type: "uuid[]",
                    nullable: false,
                    defaultValueSql: "'{}'"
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
                table.PrimaryKey("pk_announcements", x => x.id);
                table.CheckConstraint(
                    "ck_announcements_audience",
                    "(audience_scope = 'Everyone') = (cardinality(audience_ids) = 0)"
                );
                table.ForeignKey(
                    name: "fk_announcements_employees_author_id",
                    column: x => x.author_id,
                    principalTable: "employees",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_announcements_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "assets",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                asset_type_id = table.Column<Guid>(type: "uuid", nullable: false),
                tag = table.Column<string>(
                    type: "character varying(50)",
                    maxLength: 50,
                    nullable: false
                ),
                name = table.Column<string>(
                    type: "character varying(100)",
                    maxLength: 100,
                    nullable: false
                ),
                description = table.Column<string>(
                    type: "character varying(500)",
                    maxLength: 500,
                    nullable: false,
                    defaultValue: ""
                ),
                purchased_on = table.Column<DateOnly>(type: "date", nullable: false),
                warranty_expires_on = table.Column<DateOnly>(type: "date", nullable: true),
                condition = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false,
                    defaultValue: "New"
                ),
                status = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false,
                    defaultValue: "Available"
                ),
                holder_id = table.Column<Guid>(type: "uuid", nullable: true),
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
                table.PrimaryKey("pk_assets", x => x.id);
                table.CheckConstraint(
                    "ck_assets_holder_matches_status",
                    "(status = 'Assigned') = (holder_id IS NOT NULL)"
                );
                table.CheckConstraint(
                    "ck_assets_warranty",
                    "warranty_expires_on IS NULL OR warranty_expires_on >= purchased_on"
                );
                table.ForeignKey(
                    name: "fk_assets_asset_types_asset_type_id",
                    column: x => x.asset_type_id,
                    principalTable: "asset_types",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_assets_employees_holder_id",
                    column: x => x.holder_id,
                    principalTable: "employees",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_assets_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "attendance_corrections",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                employee_id = table.Column<Guid>(type: "uuid", nullable: false),
                date = table.Column<DateOnly>(type: "date", nullable: false),
                reason = table.Column<string>(
                    type: "character varying(500)",
                    maxLength: 500,
                    nullable: false
                ),
                proposed_check_in = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: false
                ),
                proposed_check_out = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: false
                ),
                status = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false,
                    defaultValue: "Waiting"
                ),
                decided_by = table.Column<Guid>(type: "uuid", nullable: true),
                decided_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: true
                ),
                decision_note = table.Column<string>(
                    type: "character varying(500)",
                    maxLength: 500,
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
                table.PrimaryKey("pk_attendance_corrections", x => x.id);
                table.CheckConstraint(
                    "ck_attendance_corrections_decision",
                    "(status IN ('Approved','Rejected')) = (decided_at IS NOT NULL)"
                );
                table.CheckConstraint(
                    "ck_attendance_corrections_order",
                    "proposed_check_in < proposed_check_out"
                );
                table.ForeignKey(
                    name: "fk_attendance_corrections_employees_employee_id",
                    column: x => x.employee_id,
                    principalTable: "employees",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_attendance_corrections_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "attendance_days",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                employee_id = table.Column<Guid>(type: "uuid", nullable: false),
                date = table.Column<DateOnly>(type: "date", nullable: false),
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
                table.PrimaryKey("pk_attendance_days", x => x.id);
                table.ForeignKey(
                    name: "fk_attendance_days_employees_employee_id",
                    column: x => x.employee_id,
                    principalTable: "employees",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_attendance_days_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "candidates",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(
                    type: "character varying(200)",
                    maxLength: 200,
                    nullable: false
                ),
                email = table.Column<string>(
                    type: "character varying(256)",
                    maxLength: 256,
                    nullable: false
                ),
                phone = table.Column<string>(
                    type: "character varying(30)",
                    maxLength: 30,
                    nullable: false,
                    defaultValue: ""
                ),
                job_title = table.Column<string>(
                    type: "character varying(100)",
                    maxLength: 100,
                    nullable: false,
                    defaultValue: ""
                ),
                department_id = table.Column<Guid>(type: "uuid", nullable: true),
                hired_employee_id = table.Column<Guid>(type: "uuid", nullable: true),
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
                table.PrimaryKey("pk_candidates", x => x.id);
                table.ForeignKey(
                    name: "fk_candidates_departments_department_id",
                    column: x => x.department_id,
                    principalTable: "departments",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_candidates_employees_hired_employee_id",
                    column: x => x.hired_employee_id,
                    principalTable: "employees",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_candidates_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "comments",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                company_id = table.Column<Guid>(type: "uuid", nullable: true),
                employee_id = table.Column<Guid>(type: "uuid", nullable: true),
                author_id = table.Column<Guid>(type: "uuid", nullable: false),
                body = table.Column<string>(
                    type: "character varying(2000)",
                    maxLength: 2000,
                    nullable: false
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
                table.PrimaryKey("pk_comments", x => x.id);
                table.CheckConstraint(
                    "ck_comments_one_target",
                    "num_nonnulls(company_id, employee_id) = 1"
                );
                table.ForeignKey(
                    name: "fk_comments_companies_company_id",
                    column: x => x.company_id,
                    principalTable: "companies",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
                table.ForeignKey(
                    name: "fk_comments_employees_author_id",
                    column: x => x.author_id,
                    principalTable: "employees",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_comments_employees_employee_id",
                    column: x => x.employee_id,
                    principalTable: "employees",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_comments_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "exit_requests",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                employee_id = table.Column<Guid>(type: "uuid", nullable: false),
                filed_by_id = table.Column<Guid>(type: "uuid", nullable: false),
                kind = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false
                ),
                last_working_date = table.Column<DateOnly>(type: "date", nullable: false),
                reason = table.Column<string>(
                    type: "character varying(2000)",
                    maxLength: 2000,
                    nullable: false
                ),
                discussed_with_employee = table.Column<bool>(
                    type: "boolean",
                    nullable: false,
                    defaultValue: false
                ),
                status = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false,
                    defaultValue: "Waiting"
                ),
                decided_by = table.Column<Guid>(type: "uuid", nullable: true),
                decided_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: true
                ),
                decision_note = table.Column<string>(
                    type: "character varying(2000)",
                    maxLength: 2000,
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
                table.PrimaryKey("pk_exit_requests", x => x.id);
                table.CheckConstraint(
                    "ck_exit_requests_decision",
                    "(status IN ('Approved','Rejected')) = (decided_at IS NOT NULL)"
                );
                table.ForeignKey(
                    name: "fk_exit_requests_employees_employee_id",
                    column: x => x.employee_id,
                    principalTable: "employees",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_exit_requests_employees_filed_by_id",
                    column: x => x.filed_by_id,
                    principalTable: "employees",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_exit_requests_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "expense_requests",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                employee_id = table.Column<Guid>(type: "uuid", nullable: false),
                title = table.Column<string>(
                    type: "character varying(200)",
                    maxLength: 200,
                    nullable: false
                ),
                status = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false,
                    defaultValue: "Waiting"
                ),
                decided_by = table.Column<Guid>(type: "uuid", nullable: true),
                decided_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: true
                ),
                decision_note = table.Column<string>(
                    type: "character varying(500)",
                    maxLength: 500,
                    nullable: false,
                    defaultValue: ""
                ),
                paid_by = table.Column<Guid>(type: "uuid", nullable: true),
                paid_at = table.Column<DateTimeOffset>(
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
                table.PrimaryKey("pk_expense_requests", x => x.id);
                table.CheckConstraint(
                    "ck_expense_requests_decision",
                    "(status IN ('Approved','Rejected','Paid')) = (decided_at IS NOT NULL)"
                );
                table.CheckConstraint(
                    "ck_expense_requests_paid",
                    "(status = 'Paid') = (paid_at IS NOT NULL)"
                );
                table.ForeignKey(
                    name: "fk_expense_requests_employees_employee_id",
                    column: x => x.employee_id,
                    principalTable: "employees",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_expense_requests_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "leave_balance_adjustments",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                employee_id = table.Column<Guid>(type: "uuid", nullable: false),
                leave_policy_id = table.Column<Guid>(type: "uuid", nullable: false),
                balance_days = table.Column<decimal>(
                    type: "numeric(5,2)",
                    precision: 5,
                    scale: 2,
                    nullable: false
                ),
                effective_on = table.Column<DateOnly>(type: "date", nullable: false),
                reason = table.Column<string>(
                    type: "character varying(500)",
                    maxLength: 500,
                    nullable: false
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
                table.PrimaryKey("pk_leave_balance_adjustments", x => x.id);
                table.ForeignKey(
                    name: "fk_leave_balance_adjustments_employees_employee_id",
                    column: x => x.employee_id,
                    principalTable: "employees",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_leave_balance_adjustments_leave_policies_leave_policy_id",
                    column: x => x.leave_policy_id,
                    principalTable: "leave_policies",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_leave_balance_adjustments_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "leave_requests",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                employee_id = table.Column<Guid>(type: "uuid", nullable: false),
                leave_policy_id = table.Column<Guid>(type: "uuid", nullable: false),
                start_date = table.Column<DateOnly>(type: "date", nullable: false),
                end_date = table.Column<DateOnly>(type: "date", nullable: false),
                reason = table.Column<string>(
                    type: "character varying(500)",
                    maxLength: 500,
                    nullable: false,
                    defaultValue: ""
                ),
                status = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false,
                    defaultValue: "Waiting"
                ),
                decided_by = table.Column<Guid>(type: "uuid", nullable: true),
                decided_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: true
                ),
                decision_note = table.Column<string>(
                    type: "character varying(500)",
                    maxLength: 500,
                    nullable: false,
                    defaultValue: ""
                ),
                cancelled_by = table.Column<Guid>(type: "uuid", nullable: true),
                cancelled_at = table.Column<DateTimeOffset>(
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
                table.PrimaryKey("pk_leave_requests", x => x.id);
                table.UniqueConstraint("ux_leave_requests_id_employee_id", x => new
                {
                    x.id,
                    x.employee_id,
                });
                table.CheckConstraint(
                    "ck_leave_requests_range",
                    "start_date <= end_date AND end_date - start_date <= 365"
                );
                table.CheckConstraint(
                    "ck_leave_requests_state",
                    "(status = 'Waiting' AND decided_at IS NULL AND cancelled_at IS NULL) OR (status IN ('Approved','Rejected') AND decided_at IS NOT NULL AND cancelled_at IS NULL) OR (status = 'Cancelled' AND cancelled_at IS NOT NULL)"
                );
                table.ForeignKey(
                    name: "fk_leave_requests_employees_employee_id",
                    column: x => x.employee_id,
                    principalTable: "employees",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_leave_requests_leave_policies_leave_policy_id",
                    column: x => x.leave_policy_id,
                    principalTable: "leave_policies",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_leave_requests_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "loans",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                employee_id = table.Column<Guid>(type: "uuid", nullable: false),
                loan_type_id = table.Column<Guid>(type: "uuid", nullable: false),
                amount = table.Column<decimal>(
                    type: "numeric(14,2)",
                    precision: 14,
                    scale: 2,
                    nullable: false
                ),
                reason = table.Column<string>(
                    type: "character varying(1000)",
                    maxLength: 1000,
                    nullable: false,
                    defaultValue: ""
                ),
                status = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false,
                    defaultValue: "Waiting"
                ),
                decided_by = table.Column<Guid>(type: "uuid", nullable: true),
                decided_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: true
                ),
                decision_note = table.Column<string>(
                    type: "character varying(500)",
                    maxLength: 500,
                    nullable: false,
                    defaultValue: ""
                ),
                paid_out_on = table.Column<DateOnly>(type: "date", nullable: true),
                completed_on = table.Column<DateOnly>(type: "date", nullable: true),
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
                table.PrimaryKey("pk_loans", x => x.id);
                table.CheckConstraint("ck_loans_amount", "amount > 0");
                table.CheckConstraint(
                    "ck_loans_dates",
                    "completed_on IS NULL OR (paid_out_on IS NOT NULL AND completed_on >= paid_out_on)"
                );
                table.CheckConstraint(
                    "ck_loans_state",
                    "(status = 'Waiting' AND decided_at IS NULL AND paid_out_on IS NULL AND completed_on IS NULL) OR (status IN ('Approved','Rejected') AND decided_at IS NOT NULL AND paid_out_on IS NULL AND completed_on IS NULL) OR (status = 'PaidOut' AND decided_at IS NOT NULL AND paid_out_on IS NOT NULL AND completed_on IS NULL) OR (status = 'Completed' AND decided_at IS NOT NULL AND paid_out_on IS NOT NULL AND completed_on IS NOT NULL)"
                );
                table.ForeignKey(
                    name: "fk_loans_employees_employee_id",
                    column: x => x.employee_id,
                    principalTable: "employees",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_loans_loan_types_loan_type_id",
                    column: x => x.loan_type_id,
                    principalTable: "loan_types",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_loans_organizations_organization_id",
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
            name: "pay_structures",
            columns: table => new
            {
                employee_id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                basic_salary = table.Column<decimal>(
                    type: "numeric(14,2)",
                    precision: 14,
                    scale: 2,
                    nullable: false,
                    defaultValue: 0m
                ),
                payment_method = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false,
                    defaultValue: "BankTransfer"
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
                table.PrimaryKey("pk_pay_structures", x => x.employee_id);
                table.CheckConstraint("ck_pay_structures_basic_salary", "basic_salary >= 0");
                table.ForeignKey(
                    name: "fk_pay_structures_employees_employee_id",
                    column: x => x.employee_id,
                    principalTable: "employees",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
                table.ForeignKey(
                    name: "fk_pay_structures_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "praises",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                giver_id = table.Column<Guid>(type: "uuid", nullable: false),
                recipient_id = table.Column<Guid>(type: "uuid", nullable: false),
                badge = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false
                ),
                message = table.Column<string>(
                    type: "character varying(500)",
                    maxLength: 500,
                    nullable: false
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
                table.PrimaryKey("pk_praises", x => x.id);
                table.CheckConstraint("ck_praises_not_self", "giver_id <> recipient_id");
                table.ForeignKey(
                    name: "fk_praises_employees_giver_id",
                    column: x => x.giver_id,
                    principalTable: "employees",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_praises_employees_recipient_id",
                    column: x => x.recipient_id,
                    principalTable: "employees",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_praises_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "shift_assignments",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                employee_id = table.Column<Guid>(type: "uuid", nullable: false),
                shift_id = table.Column<Guid>(type: "uuid", nullable: false),
                starts_on = table.Column<DateOnly>(type: "date", nullable: false),
                note = table.Column<string>(
                    type: "character varying(500)",
                    maxLength: 500,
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
                table.PrimaryKey("pk_shift_assignments", x => x.id);
                table.ForeignKey(
                    name: "fk_shift_assignments_employees_employee_id",
                    column: x => x.employee_id,
                    principalTable: "employees",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
                table.ForeignKey(
                    name: "fk_shift_assignments_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
                table.ForeignKey(
                    name: "fk_shift_assignments_shifts_shift_id",
                    column: x => x.shift_id,
                    principalTable: "shifts",
                    principalColumn: "id"
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "document_type_fields",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                document_type_id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(
                    type: "character varying(100)",
                    maxLength: 100,
                    nullable: false,
                    collation: "case_insensitive"
                ),
                field_type = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false
                ),
                is_mandatory = table.Column<bool>(
                    type: "boolean",
                    nullable: false,
                    defaultValue: false
                ),
                position = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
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
                table.PrimaryKey("pk_document_type_fields", x => x.id);
                table.ForeignKey(
                    name: "fk_document_type_fields_document_types_document_type_id",
                    column: x => x.document_type_id,
                    principalTable: "document_types",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
                table.ForeignKey(
                    name: "fk_document_type_fields_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "employee_documents",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                employee_id = table.Column<Guid>(type: "uuid", nullable: false),
                document_type_id = table.Column<Guid>(type: "uuid", nullable: false),
                status = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false,
                    defaultValue: "Waiting"
                ),
                expires_on = table.Column<DateOnly>(type: "date", nullable: true),
                decided_by = table.Column<Guid>(type: "uuid", nullable: true),
                decided_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: true
                ),
                rejection_reason = table.Column<string>(
                    type: "character varying(500)",
                    maxLength: 500,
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
                table.PrimaryKey("pk_employee_documents", x => x.id);
                table.CheckConstraint(
                    "ck_employee_documents_decision",
                    "(status = 'Waiting') = (decided_at IS NULL)"
                );
                table.CheckConstraint(
                    "ck_employee_documents_rejection",
                    "(status = 'Rejected') = (rejection_reason IS NOT NULL)"
                );
                table.ForeignKey(
                    name: "fk_employee_documents_document_types_document_type_id",
                    column: x => x.document_type_id,
                    principalTable: "document_types",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_employee_documents_employees_employee_id",
                    column: x => x.employee_id,
                    principalTable: "employees",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_employee_documents_organizations_organization_id",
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

        migrationBuilder.CreateTable(
            name: "announcement_comments",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                announcement_id = table.Column<Guid>(type: "uuid", nullable: false),
                parent_comment_id = table.Column<Guid>(type: "uuid", nullable: true),
                author_id = table.Column<Guid>(type: "uuid", nullable: false),
                body = table.Column<string>(
                    type: "character varying(2000)",
                    maxLength: 2000,
                    nullable: false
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
                table.PrimaryKey("pk_announcement_comments", x => x.id);
                table.CheckConstraint(
                    "ck_announcement_comments_parent_not_self",
                    "parent_comment_id <> id"
                );
                table.ForeignKey(
                    name: "fk_announcement_comments_announcement_comments_parent_comment_i",
                    column: x => x.parent_comment_id,
                    principalTable: "announcement_comments",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
                table.ForeignKey(
                    name: "fk_announcement_comments_announcements_announcement_id",
                    column: x => x.announcement_id,
                    principalTable: "announcements",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
                table.ForeignKey(
                    name: "fk_announcement_comments_employees_author_id",
                    column: x => x.author_id,
                    principalTable: "employees",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_announcement_comments_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "announcement_likes",
            columns: table => new
            {
                announcement_id = table.Column<Guid>(type: "uuid", nullable: false),
                employee_id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: false
                ),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_announcement_likes", x => new
                {
                    x.announcement_id,
                    x.employee_id,
                });
                table.ForeignKey(
                    name: "fk_announcement_likes_announcements_announcement_id",
                    column: x => x.announcement_id,
                    principalTable: "announcements",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
                table.ForeignKey(
                    name: "fk_announcement_likes_employees_employee_id",
                    column: x => x.employee_id,
                    principalTable: "employees",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
                table.ForeignKey(
                    name: "fk_announcement_likes_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "announcement_mentions",
            columns: table => new
            {
                announcement_id = table.Column<Guid>(type: "uuid", nullable: false),
                employee_id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: false
                ),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_announcement_mentions", x => new
                {
                    x.announcement_id,
                    x.employee_id,
                });
                table.ForeignKey(
                    name: "fk_announcement_mentions_announcements_announcement_id",
                    column: x => x.announcement_id,
                    principalTable: "announcements",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
                table.ForeignKey(
                    name: "fk_announcement_mentions_employees_employee_id",
                    column: x => x.employee_id,
                    principalTable: "employees",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
                table.ForeignKey(
                    name: "fk_announcement_mentions_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "asset_history_entries",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                asset_id = table.Column<Guid>(type: "uuid", nullable: false),
                kind = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false
                ),
                occurred_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: false
                ),
                actor_id = table.Column<Guid>(type: "uuid", nullable: true),
                holder_id = table.Column<Guid>(type: "uuid", nullable: true),
                old_value = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: true
                ),
                new_value = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: true
                ),
                note = table.Column<string>(
                    type: "character varying(500)",
                    maxLength: 500,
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
                table.PrimaryKey("pk_asset_history_entries", x => x.id);
                table.ForeignKey(
                    name: "fk_asset_history_entries_assets_asset_id",
                    column: x => x.asset_id,
                    principalTable: "assets",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
                table.ForeignKey(
                    name: "fk_asset_history_entries_employees_holder_id",
                    column: x => x.holder_id,
                    principalTable: "employees",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_asset_history_entries_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "attendance_punches",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                attendance_day_id = table.Column<Guid>(type: "uuid", nullable: false),
                kind = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false
                ),
                occurred_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: false
                ),
                source = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false
                ),
                created_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: false
                ),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_attendance_punches", x => x.id);
                table.ForeignKey(
                    name: "fk_attendance_punches_attendance_days_attendance_day_id",
                    column: x => x.attendance_day_id,
                    principalTable: "attendance_days",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
                table.ForeignKey(
                    name: "fk_attendance_punches_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "candidate_tasks",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                candidate_id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(
                    type: "character varying(200)",
                    maxLength: 200,
                    nullable: false
                ),
                description = table.Column<string>(
                    type: "character varying(2000)",
                    maxLength: 2000,
                    nullable: false,
                    defaultValue: ""
                ),
                starts_on = table.Column<DateOnly>(type: "date", nullable: false),
                ends_on = table.Column<DateOnly>(type: "date", nullable: false),
                feedback_provider_id = table.Column<Guid>(type: "uuid", nullable: true),
                status = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false,
                    defaultValue: "NotStarted"
                ),
                feedback = table.Column<string>(
                    type: "character varying(2000)",
                    maxLength: 2000,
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
                table.PrimaryKey("pk_candidate_tasks", x => x.id);
                table.CheckConstraint("ck_candidate_tasks_dates", "ends_on >= starts_on");
                table.ForeignKey(
                    name: "fk_candidate_tasks_candidates_candidate_id",
                    column: x => x.candidate_id,
                    principalTable: "candidates",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
                table.ForeignKey(
                    name: "fk_candidate_tasks_employees_feedback_provider_id",
                    column: x => x.feedback_provider_id,
                    principalTable: "employees",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_candidate_tasks_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "job_offers",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                candidate_id = table.Column<Guid>(type: "uuid", nullable: false),
                job_title = table.Column<string>(
                    type: "character varying(100)",
                    maxLength: 100,
                    nullable: false
                ),
                company_id = table.Column<Guid>(type: "uuid", nullable: false),
                department_id = table.Column<Guid>(type: "uuid", nullable: true),
                work_type = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false,
                    defaultValue: "Permanent"
                ),
                time_type = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false,
                    defaultValue: "FullTime"
                ),
                joining_date = table.Column<DateOnly>(type: "date", nullable: false),
                valid_until = table.Column<DateOnly>(type: "date", nullable: false),
                basic_salary = table.Column<decimal>(
                    type: "numeric(14,2)",
                    precision: 14,
                    scale: 2,
                    nullable: true
                ),
                payment_method = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false,
                    defaultValue: "BankTransfer"
                ),
                status = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false,
                    defaultValue: "Draft"
                ),
                released_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: true
                ),
                released_by = table.Column<Guid>(type: "uuid", nullable: true),
                responded_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: true
                ),
                response_recorded_by = table.Column<Guid>(type: "uuid", nullable: true),
                response_note = table.Column<string>(
                    type: "character varying(500)",
                    maxLength: 500,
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
                table.PrimaryKey("pk_job_offers", x => x.id);
                table.CheckConstraint(
                    "ck_job_offers_basic_salary",
                    "basic_salary IS NULL OR basic_salary >= 0"
                );
                table.CheckConstraint(
                    "ck_job_offers_state",
                    "(status = 'Draft' AND released_at IS NULL AND responded_at IS NULL) OR (status = 'Released' AND released_at IS NOT NULL AND responded_at IS NULL) OR (status IN ('Accepted','Rejected') AND released_at IS NOT NULL AND responded_at IS NOT NULL)"
                );
                table.ForeignKey(
                    name: "fk_job_offers_candidates_candidate_id",
                    column: x => x.candidate_id,
                    principalTable: "candidates",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
                table.ForeignKey(
                    name: "fk_job_offers_companies_company_id",
                    column: x => x.company_id,
                    principalTable: "companies",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_job_offers_departments_department_id",
                    column: x => x.department_id,
                    principalTable: "departments",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_job_offers_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "comment_mentions",
            columns: table => new
            {
                comment_id = table.Column<Guid>(type: "uuid", nullable: false),
                employee_id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: false
                ),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_comment_mentions", x => new { x.comment_id, x.employee_id });
                table.ForeignKey(
                    name: "fk_comment_mentions_comments_comment_id",
                    column: x => x.comment_id,
                    principalTable: "comments",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
                table.ForeignKey(
                    name: "fk_comment_mentions_employees_employee_id",
                    column: x => x.employee_id,
                    principalTable: "employees",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
                table.ForeignKey(
                    name: "fk_comment_mentions_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "expense_items",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                expense_request_id = table.Column<Guid>(type: "uuid", nullable: false),
                expense_category_id = table.Column<Guid>(type: "uuid", nullable: false),
                title = table.Column<string>(
                    type: "character varying(200)",
                    maxLength: 200,
                    nullable: false
                ),
                spent_on = table.Column<DateOnly>(type: "date", nullable: false),
                amount = table.Column<decimal>(
                    type: "numeric(14,2)",
                    precision: 14,
                    scale: 2,
                    nullable: false
                ),
                bill_number = table.Column<string>(
                    type: "character varying(50)",
                    maxLength: 50,
                    nullable: false,
                    defaultValue: ""
                ),
                details = table.Column<string>(
                    type: "character varying(500)",
                    maxLength: 500,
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
                table.PrimaryKey("pk_expense_items", x => x.id);
                table.CheckConstraint("ck_expense_items_amount", "amount > 0");
                table.ForeignKey(
                    name: "fk_expense_items_expense_categories_expense_category_id",
                    column: x => x.expense_category_id,
                    principalTable: "expense_categories",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_expense_items_expense_requests_expense_request_id",
                    column: x => x.expense_request_id,
                    principalTable: "expense_requests",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
                table.ForeignKey(
                    name: "fk_expense_items_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "leave_request_days",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                leave_request_id = table.Column<Guid>(type: "uuid", nullable: false),
                employee_id = table.Column<Guid>(type: "uuid", nullable: false),
                date = table.Column<DateOnly>(type: "date", nullable: false),
                half = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false
                ),
                is_active = table.Column<bool>(
                    type: "boolean",
                    nullable: false,
                    defaultValue: true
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
                table.PrimaryKey("pk_leave_request_days", x => x.id);
                table.ForeignKey(
                    name: "fk_leave_request_days_leave_requests_leave_request_id_employee_",
                    columns: x => new { x.leave_request_id, x.employee_id },
                    principalTable: "leave_requests",
                    principalColumns: new[] { "id", "employee_id" },
                    onDelete: ReferentialAction.Cascade
                );
                table.ForeignKey(
                    name: "fk_leave_request_days_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "pay_structure_components",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                employee_id = table.Column<Guid>(type: "uuid", nullable: false),
                salary_component_id = table.Column<Guid>(type: "uuid", nullable: false),
                calculation = table.Column<string>(
                    type: "character varying(32)",
                    maxLength: 32,
                    nullable: false
                ),
                amount = table.Column<decimal>(
                    type: "numeric(14,2)",
                    precision: 14,
                    scale: 2,
                    nullable: true
                ),
                percentage = table.Column<decimal>(
                    type: "numeric(5,2)",
                    precision: 5,
                    scale: 2,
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
                table.PrimaryKey("pk_pay_structure_components", x => x.id);
                table.CheckConstraint(
                    "ck_pay_structure_components_calculation",
                    "(calculation = 'Flat' AND amount IS NOT NULL AND amount > 0 AND percentage IS NULL) OR (calculation = 'Percentage' AND percentage IS NOT NULL AND percentage > 0 AND percentage <= 100 AND amount IS NULL)"
                );
                table.ForeignKey(
                    name: "fk_pay_structure_components_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
                table.ForeignKey(
                    name: "fk_pay_structure_components_pay_structures_employee_id",
                    column: x => x.employee_id,
                    principalTable: "pay_structures",
                    principalColumn: "employee_id",
                    onDelete: ReferentialAction.Cascade
                );
                table.ForeignKey(
                    name: "fk_pay_structure_components_salary_components_salary_component_",
                    column: x => x.salary_component_id,
                    principalTable: "salary_components",
                    principalColumn: "id"
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "employee_document_field_values",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                employee_document_id = table.Column<Guid>(type: "uuid", nullable: false),
                document_type_field_id = table.Column<Guid>(type: "uuid", nullable: false),
                value = table.Column<string>(
                    type: "character varying(500)",
                    maxLength: 500,
                    nullable: false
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
                table.PrimaryKey("pk_employee_document_field_values", x => x.id);
                table.ForeignKey(
                    name: "fk_employee_document_field_values_document_type_fields_document",
                    column: x => x.document_type_field_id,
                    principalTable: "document_type_fields",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_employee_document_field_values_employee_documents_employee_d",
                    column: x => x.employee_document_id,
                    principalTable: "employee_documents",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
                table.ForeignKey(
                    name: "fk_employee_document_field_values_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "announcement_comment_likes",
            columns: table => new
            {
                announcement_comment_id = table.Column<Guid>(type: "uuid", nullable: false),
                employee_id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: false
                ),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_announcement_comment_likes", x => new
                {
                    x.announcement_comment_id,
                    x.employee_id,
                });
                table.ForeignKey(
                    name: "fk_announcement_comment_likes_announcement_comments_announcemen",
                    column: x => x.announcement_comment_id,
                    principalTable: "announcement_comments",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
                table.ForeignKey(
                    name: "fk_announcement_comment_likes_employees_employee_id",
                    column: x => x.employee_id,
                    principalTable: "employees",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
                table.ForeignKey(
                    name: "fk_announcement_comment_likes_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "announcement_comment_mentions",
            columns: table => new
            {
                announcement_comment_id = table.Column<Guid>(type: "uuid", nullable: false),
                employee_id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: false
                ),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_announcement_comment_mentions", x => new
                {
                    x.announcement_comment_id,
                    x.employee_id,
                });
                table.ForeignKey(
                    name: "fk_announcement_comment_mentions_announcement_comments_announce",
                    column: x => x.announcement_comment_id,
                    principalTable: "announcement_comments",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
                table.ForeignKey(
                    name: "fk_announcement_comment_mentions_employees_employee_id",
                    column: x => x.employee_id,
                    principalTable: "employees",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
                table.ForeignKey(
                    name: "fk_announcement_comment_mentions_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "expense_item_field_values",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                expense_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                expense_category_field_id = table.Column<Guid>(type: "uuid", nullable: false),
                value = table.Column<string>(
                    type: "character varying(500)",
                    maxLength: 500,
                    nullable: false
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
                table.PrimaryKey("pk_expense_item_field_values", x => x.id);
                table.ForeignKey(
                    name: "fk_expense_item_field_values_expense_category_fields_expense_ca",
                    column: x => x.expense_category_field_id,
                    principalTable: "expense_category_fields",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_expense_item_field_values_expense_items_expense_item_id",
                    column: x => x.expense_item_id,
                    principalTable: "expense_items",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
                table.ForeignKey(
                    name: "fk_expense_item_field_values_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder.CreateIndex(
            name: "ix_account_tokens_account_id",
            table: "account_tokens",
            column: "account_id"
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
            name: "ix_announcement_comment_likes_employee_id",
            table: "announcement_comment_likes",
            column: "employee_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_announcement_comment_likes_organization_id",
            table: "announcement_comment_likes",
            column: "organization_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_announcement_comment_mentions_employee_id",
            table: "announcement_comment_mentions",
            column: "employee_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_announcement_comment_mentions_organization_id",
            table: "announcement_comment_mentions",
            column: "organization_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_announcement_comments_announcement_id",
            table: "announcement_comments",
            column: "announcement_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_announcement_comments_author_id",
            table: "announcement_comments",
            column: "author_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_announcement_comments_organization_id",
            table: "announcement_comments",
            column: "organization_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_announcement_comments_parent_comment_id",
            table: "announcement_comments",
            column: "parent_comment_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_announcement_likes_employee_id",
            table: "announcement_likes",
            column: "employee_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_announcement_likes_organization_id",
            table: "announcement_likes",
            column: "organization_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_announcement_mentions_employee_id",
            table: "announcement_mentions",
            column: "employee_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_announcement_mentions_organization_id",
            table: "announcement_mentions",
            column: "organization_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_announcements_author_id",
            table: "announcements",
            column: "author_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_announcements_organization_id_created_at",
            table: "announcements",
            columns: new[] { "organization_id", "created_at" },
            descending: new[] { false, true }
        );

        migrationBuilder.CreateIndex(
            name: "ux_asset_categories_organization_id_name",
            table: "asset_categories",
            columns: new[] { "organization_id", "name" },
            unique: true
        );

        migrationBuilder.CreateIndex(
            name: "ix_asset_history_entries_asset_id_occurred_at",
            table: "asset_history_entries",
            columns: new[] { "asset_id", "occurred_at" },
            descending: new[] { false, true }
        );

        migrationBuilder.CreateIndex(
            name: "ix_asset_history_entries_holder_id",
            table: "asset_history_entries",
            column: "holder_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_asset_history_entries_organization_id",
            table: "asset_history_entries",
            column: "organization_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_asset_types_organization_id",
            table: "asset_types",
            column: "organization_id"
        );

        migrationBuilder.CreateIndex(
            name: "ux_asset_types_asset_category_id_name",
            table: "asset_types",
            columns: new[] { "asset_category_id", "name" },
            unique: true
        );

        migrationBuilder.CreateIndex(
            name: "ix_assets_asset_type_id",
            table: "assets",
            column: "asset_type_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_assets_holder_id",
            table: "assets",
            column: "holder_id"
        );

        migrationBuilder.CreateIndex(
            name: "ux_assets_organization_id_tag",
            table: "assets",
            columns: new[] { "organization_id", "tag" },
            unique: true
        );

        migrationBuilder.CreateIndex(
            name: "ix_attendance_corrections_employee_id",
            table: "attendance_corrections",
            column: "employee_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_attendance_corrections_organization_id_status",
            table: "attendance_corrections",
            columns: new[] { "organization_id", "status" }
        );

        migrationBuilder.CreateIndex(
            name: "ux_attendance_corrections_employee_id_date_waiting",
            table: "attendance_corrections",
            columns: new[] { "employee_id", "date" },
            unique: true,
            filter: "status = 'Waiting'"
        );

        migrationBuilder.CreateIndex(
            name: "ix_attendance_days_organization_id_date",
            table: "attendance_days",
            columns: new[] { "organization_id", "date" }
        );

        migrationBuilder.CreateIndex(
            name: "ux_attendance_days_employee_id_date",
            table: "attendance_days",
            columns: new[] { "employee_id", "date" },
            unique: true
        );

        migrationBuilder.CreateIndex(
            name: "ix_attendance_punches_organization_id",
            table: "attendance_punches",
            column: "organization_id"
        );

        migrationBuilder.CreateIndex(
            name: "ux_attendance_punches_attendance_day_id_occurred_at",
            table: "attendance_punches",
            columns: new[] { "attendance_day_id", "occurred_at" },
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
            name: "ix_board_members_organization_id",
            table: "board_members",
            column: "organization_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_candidate_tasks_candidate_id",
            table: "candidate_tasks",
            column: "candidate_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_candidate_tasks_feedback_provider_id",
            table: "candidate_tasks",
            column: "feedback_provider_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_candidate_tasks_organization_id",
            table: "candidate_tasks",
            column: "organization_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_candidates_department_id",
            table: "candidates",
            column: "department_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_candidates_organization_id",
            table: "candidates",
            column: "organization_id"
        );

        migrationBuilder.CreateIndex(
            name: "ux_candidates_hired_employee_id",
            table: "candidates",
            column: "hired_employee_id",
            unique: true,
            filter: "hired_employee_id IS NOT NULL"
        );

        migrationBuilder.CreateIndex(
            name: "ix_comment_mentions_employee_id",
            table: "comment_mentions",
            column: "employee_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_comment_mentions_organization_id",
            table: "comment_mentions",
            column: "organization_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_comments_author_id",
            table: "comments",
            column: "author_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_comments_company_id",
            table: "comments",
            column: "company_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_comments_employee_id",
            table: "comments",
            column: "employee_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_comments_organization_id",
            table: "comments",
            column: "organization_id"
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
            name: "ux_departments_organization_id_name",
            table: "departments",
            columns: new[] { "organization_id", "name" },
            unique: true
        );

        migrationBuilder.CreateIndex(
            name: "ux_document_folders_organization_id_kind_name",
            table: "document_folders",
            columns: new[] { "organization_id", "kind", "name" },
            unique: true
        );

        migrationBuilder.CreateIndex(
            name: "ix_document_type_fields_organization_id",
            table: "document_type_fields",
            column: "organization_id"
        );

        migrationBuilder.CreateIndex(
            name: "ux_document_type_fields_document_type_id_name",
            table: "document_type_fields",
            columns: new[] { "document_type_id", "name" },
            unique: true
        );

        migrationBuilder.CreateIndex(
            name: "ix_document_types_document_folder_id",
            table: "document_types",
            column: "document_folder_id"
        );

        migrationBuilder.CreateIndex(
            name: "ux_document_types_organization_id_name",
            table: "document_types",
            columns: new[] { "organization_id", "name" },
            unique: true
        );

        migrationBuilder.CreateIndex(
            name: "ix_employee_document_field_values_document_type_field_id",
            table: "employee_document_field_values",
            column: "document_type_field_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_employee_document_field_values_organization_id",
            table: "employee_document_field_values",
            column: "organization_id"
        );

        migrationBuilder.CreateIndex(
            name: "ux_employee_document_field_values_document_field",
            table: "employee_document_field_values",
            columns: new[] { "employee_document_id", "document_type_field_id" },
            unique: true
        );

        migrationBuilder.CreateIndex(
            name: "ix_employee_documents_document_type_id",
            table: "employee_documents",
            column: "document_type_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_employee_documents_employee_id",
            table: "employee_documents",
            column: "employee_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_employee_documents_organization_id_expires_on",
            table: "employee_documents",
            columns: new[] { "organization_id", "expires_on" },
            filter: "expires_on IS NOT NULL"
        );

        migrationBuilder.CreateIndex(
            name: "ix_employee_documents_organization_id_status",
            table: "employee_documents",
            columns: new[] { "organization_id", "status" }
        );

        migrationBuilder.CreateIndex(
            name: "ux_employee_documents_employee_id_document_type_id_waiting",
            table: "employee_documents",
            columns: new[] { "employee_id", "document_type_id" },
            unique: true,
            filter: "status = 'Waiting'"
        );

        migrationBuilder.CreateIndex(
            name: "ix_employees_company_id",
            table: "employees",
            column: "company_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_employees_department_id",
            table: "employees",
            column: "department_id"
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
            name: "ix_exit_requests_employee_id",
            table: "exit_requests",
            column: "employee_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_exit_requests_filed_by_id",
            table: "exit_requests",
            column: "filed_by_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_exit_requests_organization_id_status",
            table: "exit_requests",
            columns: new[] { "organization_id", "status" }
        );

        migrationBuilder.CreateIndex(
            name: "ux_exit_requests_employee_id_waiting",
            table: "exit_requests",
            column: "employee_id",
            unique: true,
            filter: "status = 'Waiting'"
        );

        migrationBuilder.CreateIndex(
            name: "ux_expense_categories_organization_id_name",
            table: "expense_categories",
            columns: new[] { "organization_id", "name" },
            unique: true
        );

        migrationBuilder.CreateIndex(
            name: "ix_expense_category_fields_organization_id",
            table: "expense_category_fields",
            column: "organization_id"
        );

        migrationBuilder.CreateIndex(
            name: "ux_expense_category_fields_expense_category_id_name",
            table: "expense_category_fields",
            columns: new[] { "expense_category_id", "name" },
            unique: true
        );

        migrationBuilder.CreateIndex(
            name: "ix_expense_item_field_values_expense_category_field_id",
            table: "expense_item_field_values",
            column: "expense_category_field_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_expense_item_field_values_organization_id",
            table: "expense_item_field_values",
            column: "organization_id"
        );

        migrationBuilder.CreateIndex(
            name: "ux_expense_item_field_values_item_field",
            table: "expense_item_field_values",
            columns: new[] { "expense_item_id", "expense_category_field_id" },
            unique: true
        );

        migrationBuilder.CreateIndex(
            name: "ix_expense_items_expense_category_id",
            table: "expense_items",
            column: "expense_category_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_expense_items_expense_request_id",
            table: "expense_items",
            column: "expense_request_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_expense_items_organization_id",
            table: "expense_items",
            column: "organization_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_expense_requests_employee_id",
            table: "expense_requests",
            column: "employee_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_expense_requests_organization_id_status",
            table: "expense_requests",
            columns: new[] { "organization_id", "status" }
        );

        migrationBuilder.CreateIndex(
            name: "ux_holiday_sets_organization_id_name",
            table: "holiday_sets",
            columns: new[] { "organization_id", "name" },
            unique: true
        );

        migrationBuilder.CreateIndex(
            name: "ix_holidays_organization_id",
            table: "holidays",
            column: "organization_id"
        );

        migrationBuilder.CreateIndex(
            name: "ux_holidays_holiday_set_id_date",
            table: "holidays",
            columns: new[] { "holiday_set_id", "date" },
            unique: true
        );

        migrationBuilder.CreateIndex(
            name: "ix_job_offers_company_id",
            table: "job_offers",
            column: "company_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_job_offers_department_id",
            table: "job_offers",
            column: "department_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_job_offers_organization_id",
            table: "job_offers",
            column: "organization_id"
        );

        migrationBuilder.CreateIndex(
            name: "ux_job_offers_candidate_id",
            table: "job_offers",
            column: "candidate_id",
            unique: true
        );

        migrationBuilder.CreateIndex(
            name: "ix_leave_balance_adjustments_leave_policy_id",
            table: "leave_balance_adjustments",
            column: "leave_policy_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_leave_balance_adjustments_organization_id",
            table: "leave_balance_adjustments",
            column: "organization_id"
        );

        migrationBuilder.CreateIndex(
            name: "ux_leave_balance_adjustments_employee_id_leave_policy_id",
            table: "leave_balance_adjustments",
            columns: new[] { "employee_id", "leave_policy_id" },
            unique: true
        );

        migrationBuilder.CreateIndex(
            name: "ux_leave_policies_organization_id_name",
            table: "leave_policies",
            columns: new[] { "organization_id", "name" },
            unique: true
        );

        migrationBuilder.CreateIndex(
            name: "ix_leave_request_days_leave_request_id_employee_id",
            table: "leave_request_days",
            columns: new[] { "leave_request_id", "employee_id" }
        );

        migrationBuilder.CreateIndex(
            name: "ix_leave_request_days_organization_id",
            table: "leave_request_days",
            column: "organization_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_leave_request_days_organization_id_date",
            table: "leave_request_days",
            columns: new[] { "organization_id", "date" },
            filter: "is_active"
        );

        migrationBuilder.CreateIndex(
            name: "ux_leave_request_days_employee_id_date_half_active",
            table: "leave_request_days",
            columns: new[] { "employee_id", "date", "half" },
            unique: true,
            filter: "is_active"
        );

        migrationBuilder.CreateIndex(
            name: "ux_leave_request_days_leave_request_id_date_half",
            table: "leave_request_days",
            columns: new[] { "leave_request_id", "date", "half" },
            unique: true
        );

        migrationBuilder.CreateIndex(
            name: "ix_leave_requests_employee_id",
            table: "leave_requests",
            column: "employee_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_leave_requests_leave_policy_id",
            table: "leave_requests",
            column: "leave_policy_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_leave_requests_organization_id_status",
            table: "leave_requests",
            columns: new[] { "organization_id", "status" }
        );

        migrationBuilder.CreateIndex(
            name: "ux_loan_types_organization_id_name",
            table: "loan_types",
            columns: new[] { "organization_id", "name" },
            unique: true
        );

        migrationBuilder.CreateIndex(
            name: "ix_loans_employee_id",
            table: "loans",
            column: "employee_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_loans_loan_type_id",
            table: "loans",
            column: "loan_type_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_loans_organization_id_status",
            table: "loans",
            columns: new[] { "organization_id", "status" }
        );

        migrationBuilder.CreateIndex(
            name: "ix_milestones_organization_id_year",
            table: "milestones",
            columns: new[] { "organization_id", "year" }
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
            name: "ix_organization_documents_document_folder_id",
            table: "organization_documents",
            column: "document_folder_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_organization_documents_organization_id",
            table: "organization_documents",
            column: "organization_id"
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
            name: "ix_pay_structure_components_organization_id",
            table: "pay_structure_components",
            column: "organization_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_pay_structure_components_salary_component_id",
            table: "pay_structure_components",
            column: "salary_component_id"
        );

        migrationBuilder.CreateIndex(
            name: "ux_pay_structure_components_employee_id_salary_component_id",
            table: "pay_structure_components",
            columns: new[] { "employee_id", "salary_component_id" },
            unique: true
        );

        migrationBuilder.CreateIndex(
            name: "ix_pay_structures_organization_id",
            table: "pay_structures",
            column: "organization_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_praises_giver_id",
            table: "praises",
            column: "giver_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_praises_organization_id",
            table: "praises",
            column: "organization_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_praises_recipient_id_created_at",
            table: "praises",
            columns: new[] { "recipient_id", "created_at" },
            descending: new[] { false, true }
        );

        migrationBuilder.CreateIndex(
            name: "ux_salary_components_organization_id_name",
            table: "salary_components",
            columns: new[] { "organization_id", "name" },
            unique: true
        );

        migrationBuilder.CreateIndex(
            name: "ix_shift_assignments_organization_id",
            table: "shift_assignments",
            column: "organization_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_shift_assignments_shift_id",
            table: "shift_assignments",
            column: "shift_id"
        );

        migrationBuilder.CreateIndex(
            name: "ux_shift_assignments_employee_id_starts_on",
            table: "shift_assignments",
            columns: new[] { "employee_id", "starts_on" },
            unique: true
        );

        migrationBuilder.CreateIndex(
            name: "ix_shift_holiday_sets_holiday_set_id",
            table: "shift_holiday_sets",
            column: "holiday_set_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_shift_holiday_sets_organization_id",
            table: "shift_holiday_sets",
            column: "organization_id"
        );

        migrationBuilder.CreateIndex(
            name: "ux_shifts_organization_id_name",
            table: "shifts",
            columns: new[] { "organization_id", "name" },
            unique: true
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

        migrationBuilder.DropTable(name: "announcement_comment_likes");

        migrationBuilder.DropTable(name: "announcement_comment_mentions");

        migrationBuilder.DropTable(name: "announcement_likes");

        migrationBuilder.DropTable(name: "announcement_mentions");

        migrationBuilder.DropTable(name: "asset_history_entries");

        migrationBuilder.DropTable(name: "attendance_corrections");

        migrationBuilder.DropTable(name: "attendance_punches");

        migrationBuilder.DropTable(name: "audit_events");

        migrationBuilder.DropTable(name: "board_members");

        migrationBuilder.DropTable(name: "candidate_tasks");

        migrationBuilder.DropTable(name: "comment_mentions");

        migrationBuilder.DropTable(name: "data_protection_keys");

        migrationBuilder.DropTable(name: "employee_document_field_values");

        migrationBuilder.DropTable(name: "exit_requests");

        migrationBuilder.DropTable(name: "expense_item_field_values");

        migrationBuilder.DropTable(name: "holidays");

        migrationBuilder.DropTable(name: "job_offers");

        migrationBuilder.DropTable(name: "leave_balance_adjustments");

        migrationBuilder.DropTable(name: "leave_request_days");

        migrationBuilder.DropTable(name: "loans");

        migrationBuilder.DropTable(name: "milestones");

        migrationBuilder.DropTable(name: "notifications");

        migrationBuilder.DropTable(name: "organization_documents");

        migrationBuilder.DropTable(name: "pay_structure_components");

        migrationBuilder.DropTable(name: "praises");

        migrationBuilder.DropTable(name: "shift_assignments");

        migrationBuilder.DropTable(name: "shift_holiday_sets");

        migrationBuilder.DropTable(name: "sign_in_events");

        migrationBuilder.DropTable(name: "stored_files");

        migrationBuilder.DropTable(name: "announcement_comments");

        migrationBuilder.DropTable(name: "assets");

        migrationBuilder.DropTable(name: "attendance_days");

        migrationBuilder.DropTable(name: "comments");

        migrationBuilder.DropTable(name: "document_type_fields");

        migrationBuilder.DropTable(name: "employee_documents");

        migrationBuilder.DropTable(name: "expense_category_fields");

        migrationBuilder.DropTable(name: "expense_items");

        migrationBuilder.DropTable(name: "candidates");

        migrationBuilder.DropTable(name: "leave_requests");

        migrationBuilder.DropTable(name: "loan_types");

        migrationBuilder.DropTable(name: "pay_structures");

        migrationBuilder.DropTable(name: "salary_components");

        migrationBuilder.DropTable(name: "holiday_sets");

        migrationBuilder.DropTable(name: "shifts");

        migrationBuilder.DropTable(name: "accounts");

        migrationBuilder.DropTable(name: "announcements");

        migrationBuilder.DropTable(name: "asset_types");

        migrationBuilder.DropTable(name: "document_types");

        migrationBuilder.DropTable(name: "expense_categories");

        migrationBuilder.DropTable(name: "expense_requests");

        migrationBuilder.DropTable(name: "leave_policies");

        migrationBuilder.DropTable(name: "asset_categories");

        migrationBuilder.DropTable(name: "document_folders");

        migrationBuilder.DropTable(name: "employees");

        migrationBuilder.DropTable(name: "companies");

        migrationBuilder.DropTable(name: "departments");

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
