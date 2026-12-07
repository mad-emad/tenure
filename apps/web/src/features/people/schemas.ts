import { z } from "zod";
import {
  AccountKind,
  type ChangeAccountKindRequest,
  type ChangeWorkEmailRequest,
  type CreateEmployeeRequest,
  EmploymentEndReason,
  type EndEmploymentRequest,
  NoticePeriod,
  NullableOfGender,
  NullableOfMaritalStatus,
  type ReactivateEmployeeRequest,
  TimeType,
  type UpdateEmployeeRequest,
  type UpdateMyProfileRequest,
  WorkType,
} from "@/lib/api/generated/model";

// The API's limits (02-rules/people.md PPL-02, PPL-30, PPL-80, PPL-85), repeated for early
// feedback; the API stays the authority. Field names are the requests', so server field errors
// land on their fields. Typed against the generated requests, so an API change breaks this file.

const text = (max: number) =>
  z
    .string()
    .trim()
    .max(max, `Use ${String(max)} characters or fewer.`);

const required = (max: number, empty: string) => text(max).min(1, empty);

const phone = text(30).regex(/^[0-9 +\-()]*$/, "Use digits, spaces and + - ( ) only.");

const optionalEmail = text(255).refine(
  (value) => value === "" || z.email().safeParse(value).success,
  "Enter a valid email address.",
);

const workEmail = required(256, "Enter the work email.").pipe(
  z.email("Enter a valid email address."),
);

const date = (empty: string) => z.string({ error: empty }).min(1, empty);

/** The "None" choice of an optional select (a select has no empty item). */
export const noneValue = "none";

/** An optional choice or date: "None", an empty value or a cleared date is null. */
const optional = <T extends string>(schema: z.ZodType<T, T>) =>
  z
    .union([z.literal(noneValue), z.literal(""), z.null(), schema])
    .transform((value) => (value === "" || value === null || value === noneValue ? null : value));

const optionalId = optional(z.string());

const personFields = {
  name: required(100, "Enter the full name."),
  companyId: z.string().min(1, "Choose a company."),
  departmentId: optionalId,
  reportingManagerId: optionalId,
  jobTitle: text(100),
  joiningDate: date("Choose the joining date."),
  workType: z.enum(WorkType),
  timeType: z.enum(TimeType),
  noticePeriod: z.enum(NoticePeriod),
  workLocation: text(100),
  gender: optional(z.enum(NullableOfGender)),
  dateOfBirth: optional(z.string()),
  nationality: text(100),
  maritalStatus: optional(z.enum(NullableOfMaritalStatus)),
  phone,
  personalEmail: optionalEmail,
  address: text(200),
  emergencyContactName: text(100),
  emergencyContactPhone: phone,
  emergencyContactRelation: text(100),
};

/** "Add person" (PPL-30, PPL-40). */
export const newPersonSchema = z.object({
  ...personFields,
  workEmail,
  shiftId: z.string().min(1, "Choose a shift."),
  sendInvitation: z.boolean(),
}) satisfies z.ZodType<CreateEmployeeRequest>;

/**
 * An Admin's edit of a person (PPL-04), on the same form as "Add person": the work email has its
 * own action and the shift its own page, so their fields are hidden and not checked.
 */
export const editPersonSchema = newPersonSchema.extend({
  workEmail: z.string(),
  shiftId: z.string(),
  sendInvitation: z.boolean(),
});

/** The edit request: the person's fields without the three that only "Add person" sends. */
export function toUpdateRequest(values: PersonOutput): UpdateEmployeeRequest {
  return {
    name: values.name,
    companyId: values.companyId,
    departmentId: values.departmentId,
    reportingManagerId: values.reportingManagerId,
    jobTitle: values.jobTitle,
    joiningDate: values.joiningDate,
    workType: values.workType,
    timeType: values.timeType,
    noticePeriod: values.noticePeriod,
    workLocation: values.workLocation,
    gender: values.gender,
    dateOfBirth: values.dateOfBirth,
    nationality: values.nationality,
    maritalStatus: values.maritalStatus,
    phone: values.phone,
    personalEmail: values.personalEmail,
    address: values.address,
    emergencyContactName: values.emergencyContactName,
    emergencyContactPhone: values.emergencyContactPhone,
    emergencyContactRelation: values.emergencyContactRelation,
  };
}

/** The fields a person edits on their own profile (PPL-03). */
export const contactSchema = z.object({
  phone,
  personalEmail: optionalEmail,
  address: text(200),
  emergencyContactName: text(100),
  emergencyContactPhone: phone,
  emergencyContactRelation: text(100),
}) satisfies z.ZodType<UpdateMyProfileRequest>;

export const workEmailSchema = z.object({
  workEmail,
}) satisfies z.ZodType<ChangeWorkEmailRequest>;

export const accountKindSchema = z.object({
  kind: z.enum(AccountKind),
}) satisfies z.ZodType<ChangeAccountKindRequest>;

/** A direct report left with their manager: nothing is sent for them (PPL-81). */
export const keepValue = "keep";

/** The new manager a reassignment row names, or null while it keeps theirs or has none. */
export const chosenManager = (value: string | null | undefined): string | null =>
  value === undefined || value === null || [keepValue, noneValue, ""].includes(value)
    ? null
    : value;

/**
 * "End employment" (PPL-80, PPL-81). Each direct report keeps the person as manager, gets a new
 * one or gets none; only the changed ones are sent.
 */
export const endEmploymentSchema = z.object({
  endDate: date("Choose the last working day."),
  reason: z.enum(EmploymentEndReason, { error: "Choose a reason." }),
  note: text(500),
  reassignments: z
    .array(
      z.object({
        employeeId: z.string(),
        reportingManagerId: z.union([z.literal(keepValue), optionalId]),
      }),
    )
    .transform((rows) =>
      rows.flatMap(({ employeeId, reportingManagerId }) =>
        reportingManagerId === keepValue ? [] : [{ employeeId, reportingManagerId }],
      ),
    ),
}) satisfies z.ZodType<EndEmploymentRequest>;

/** "Reactivate" (PPL-85). */
export const reactivateSchema = z.object({
  joiningDate: date("Choose the new joining date."),
  shiftId: z.string().min(1, "Choose a shift."),
  companyId: z.string().min(1, "Choose a company."),
  departmentId: optionalId,
  jobTitle: text(100),
  reportingManagerId: optionalId,
}) satisfies z.ZodType<ReactivateEmployeeRequest>;

export type NewPersonValues = z.input<typeof newPersonSchema>;
export type PersonOutput = z.output<typeof newPersonSchema>;
export type ContactValues = z.input<typeof contactSchema>;
export type WorkEmailValues = z.input<typeof workEmailSchema>;
export type AccountKindValues = z.input<typeof accountKindSchema>;
export type EndEmploymentValues = z.input<typeof endEmploymentSchema>;
export type ReactivateValues = z.input<typeof reactivateSchema>;
