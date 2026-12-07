import { z } from "zod";
import type {
  AssignPeopleToDepartmentRequest,
  BoardMemberRequest,
  CompanyRequest,
  CreateDepartmentRequest,
  MilestoneRequest,
  UpdateAboutRequest,
  UpdateOrganizationSettingsRequest,
} from "@/lib/api/generated/model";
import { BoardMemberRole } from "@/lib/api/generated/model/boardMemberRole";
import { UpdateOrganizationSettingsRequestCurrency } from "@/lib/api/generated/model/updateOrganizationSettingsRequestCurrency";

// The API's limits (02-rules/organization.md), repeated for early feedback; the API stays the
// authority. Each schema is typed against its generated request, so an API change breaks this file.

const required = (max: number, empty: string) =>
  z
    .string()
    .trim()
    .min(1, empty)
    .max(max, `Use ${String(max)} characters or fewer.`);
const optional = (max: number) =>
  z
    .string()
    .trim()
    .max(max, `Use ${String(max)} characters or fewer.`);

export const departmentSchema = z.object({
  name: required(100, "Enter a name."),
  description: optional(500),
}) satisfies z.ZodType<CreateDepartmentRequest>;

export type DepartmentFormValues = z.infer<typeof departmentSchema>;

/** Every currency the server accepts (X-11), from the contract. */
export const currencyCodes = Object.values(UpdateOrganizationSettingsRequestCurrency);

// ORG-02 to ORG-05. The prefix is stored upper-case, so it is upper-cased here too.
export const settingsSchema = z.object({
  name: required(100, "Enter the organization's name."),
  timeZone: z.string().min(1, "Choose a time zone."),
  currency: z.enum(currencyCodes, { error: "Choose a currency from the list." }),
  employeeNumberPrefix: z
    .string()
    .trim()
    .min(1, "Enter a prefix.")
    .max(10, "Use 10 characters or fewer.")
    .regex(/^[A-Za-z0-9-]+$/, "Use letters, digits and hyphens only.")
    .transform((value) => value.toUpperCase()),
}) satisfies z.ZodType<UpdateOrganizationSettingsRequest>;

export type SettingsFormValues = z.input<typeof settingsSchema>;
export type SettingsRequest = z.output<typeof settingsSchema>;

/** Today as `YYYY-MM-DD` in the organization's time zone, for "not after today". */
export function todayIn(timeZone: string, now: Date = new Date()): string {
  return new Intl.DateTimeFormat("en-CA", { timeZone }).format(now);
}

// ORG-10: every field but the name is optional; the date of establishment is not after today.
export function companySchema(today: string) {
  return z.object({
    name: required(100, "Enter a name."),
    legalName: optional(200),
    registrationNumber: optional(100),
    parentCompanyId: z.string().nullable(),
    establishedOn: z
      .string()
      .nullable()
      .refine(
        (value) => value === null || value <= today,
        "Choose a date that is not in the future.",
      ),
    businessType: optional(100),
    sector: optional(100),
    businessDescription: optional(100),
    country: optional(100),
    region: optional(100),
    city: optional(100),
    address: optional(200),
    postalCode: optional(20),
  }) satisfies z.ZodType<CompanyRequest>;
}

export type CompanyFormValues = z.infer<ReturnType<typeof companySchema>>;

// ORG-41: plain text, each section optional.
export const aboutTextsSchema = z.object({
  heroText: optional(2000),
  missionText: optional(4000),
  valuesText: optional(4000),
}) satisfies z.ZodType<UpdateAboutRequest>;

export type AboutTextsFormValues = z.infer<typeof aboutTextsSchema>;

// ORG-42: a year from 1800 to next year, a title and an optional description.
export function milestoneSchema(currentYear: number) {
  return z.object({
    // A cleared number field holds null (UI-46).
    year: z
      .number()
      .nullable()
      .transform((value, context) => {
        if (value === null) {
          context.addIssue({ code: "custom", message: "Enter a year." });
          return z.NEVER;
        }
        return value;
      })
      .pipe(
        z
          .number()
          .int("Enter a whole year.")
          .min(1800, "Use 1800 or later.")
          .max(currentYear + 1, `Use ${String(currentYear + 1)} or earlier.`),
      ),
    title: required(200, "Enter a title."),
    description: optional(2000),
  }) satisfies z.ZodType<MilestoneRequest>;
}

export type MilestoneFormValues = z.input<ReturnType<typeof milestoneSchema>>;
export type MilestoneValues = z.output<ReturnType<typeof milestoneSchema>>;

/** The board roles in their listing order, with their labels (ORG-43). */
export const boardRoleOptions = [
  { value: BoardMemberRole.chairman, label: "Chairman" },
  { value: BoardMemberRole.viceChairman, label: "Vice chairman" },
  { value: BoardMemberRole.ceo, label: "CEO" },
  { value: BoardMemberRole.generalManager, label: "General manager" },
  { value: BoardMemberRole.member, label: "Member" },
];

export function boardRoleLabel(role: string): string {
  return boardRoleOptions.find((option) => option.value === role)?.label ?? role;
}

export const boardMemberSchema = z.object({
  name: required(150, "Enter a name."),
  role: z.enum(Object.values(BoardMemberRole), { error: "Choose a role." }),
}) satisfies z.ZodType<BoardMemberRequest>;

export type BoardMemberFormValues = z.infer<typeof boardMemberSchema>;

// ORG-22: at least one person, at most the API's 500.
export const assignPeopleSchema = z.object({
  employeeIds: z
    .array(z.string())
    .min(1, "Choose at least one person.")
    .max(500, "Choose 500 people or fewer."),
}) satisfies z.ZodType<AssignPeopleToDepartmentRequest>;

export type AssignPeopleFormValues = z.infer<typeof assignPeopleSchema>;
