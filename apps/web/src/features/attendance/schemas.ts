import { z } from "zod";
import { tagColors } from "@/components/shared/tag-dot";
import type {
  ChangeShiftRequest,
  DayOfWeek,
  EditAttendanceDayRequest,
  FileAttendanceCorrectionRequest,
  HolidaySetRequest,
  MarkFullDayRequest,
  RejectAttendanceCorrectionRequest,
  ShiftRequest,
  TagColor,
} from "@/lib/api/generated/model";

// The API's limits (02-rules/attendance.md, 02-rules/shifts-and-holidays.md), repeated for early
// feedback; the API stays the authority. Each schema is typed against the generated request, so
// an API change breaks this file.

const isoDate = z.string({ error: "Pick a date." }).regex(/^\d{4}-\d{2}-\d{2}$/, "Pick a date.");

// The time input gives HH:mm; the API takes a time of day as HH:mm:ss.
const timeOfDay = z
  .string({ error: "Enter a time." })
  .regex(/^\d{2}:\d{2}(:\d{2})?$/, "Enter a time.")
  .transform((value) => (value.length === 5 ? `${value}:00` : value));

// SHF-03: hours are entered as hours and minutes ("8:00") and sent as whole minutes. The form keeps
// the text, because a field's value and its submitted value have one type; `toShiftRequest`
// converts it.
const hoursPattern = /^(\d{1,2}):([0-5]\d)$/;

/** Whole minutes of "8:00", or null when the text is not hours and minutes. */
function parseHoursAndMinutes(value: string): number | null {
  const match = hoursPattern.exec(value.trim());
  return match === null ? null : Number(match[1]) * 60 + Number(match[2]);
}

/** "8:00" for 480 minutes, the form's value for a stored figure. */
export function toHoursAndMinutes(minutes: number): string {
  return `${String(Math.floor(minutes / 60))}:${String(minutes % 60).padStart(2, "0")}`;
}

const hoursAndMinutes = (min: number, tooShort: string) =>
  z
    .string()
    .trim()
    .regex(hoursPattern, "Enter hours and minutes, like 8:00.")
    .refine((value) => (parseHoursAndMinutes(value) ?? 0) >= min, tooShort)
    .refine((value) => (parseHoursAndMinutes(value) ?? 0) <= 1440, "At most 24:00.");

const reason = z
  .string()
  .trim()
  .min(5, "Use at least 5 characters.")
  .max(500, "Use 500 characters or fewer.");

/** ATT-50: a correction proposes one check-in and one check-out for one work date. */
export const correctionSchema = z.object({
  date: isoDate,
  checkInDate: isoDate,
  checkInTime: timeOfDay,
  checkOutDate: isoDate,
  checkOutTime: timeOfDay,
  reason,
}) satisfies z.ZodType<FileAttendanceCorrectionRequest>;

export type CorrectionFormValues = z.input<typeof correctionSchema>;

/** ATT-54: a rejection always has a note. */
export const rejectSchema = z.object({
  note: z.string().trim().min(1, "Say why.").max(500, "Use 500 characters or fewer."),
}) satisfies z.ZodType<RejectAttendanceCorrectionRequest>;

export type RejectFormValues = z.input<typeof rejectSchema>;

/** ATT-40: the punches of one work date, replaced with a reason. */
export const editDaySchema = z.object({
  punches: z
    .array(
      z.object({
        kind: z.enum(["checkIn", "checkOut"]),
        date: isoDate,
        time: timeOfDay,
      }),
    )
    .max(20, "Use 20 punches or fewer."),
  reason,
}) satisfies z.ZodType<EditAttendanceDayRequest>;

export type EditDayFormValues = z.input<typeof editDaySchema>;

/** ATT-42: one date and the people to mark. */
export const markFullDaySchema = z.object({
  date: isoDate,
  employeeIds: z.array(z.string()).min(1, "Choose at least one person.").max(500),
  replaceExisting: z.boolean(),
}) satisfies z.ZodType<MarkFullDayRequest>;

export type MarkFullDayFormValues = z.input<typeof markFullDaySchema>;

const weekDays = [
  "sunday",
  "monday",
  "tuesday",
  "wednesday",
  "thursday",
  "friday",
  "saturday",
] as const satisfies readonly DayOfWeek[];

const tagColor = z.enum(tagColors) satisfies z.ZodType<TagColor>;

const minutes = (value: string) => parseHoursAndMinutes(value) ?? 0;

// The request with the two hour figures as the text the person types.
type ShiftFormShape = Omit<ShiftRequest, "fullDayMinutes" | "halfDayMinutes"> & {
  fullDayMinutes: string;
  halfDayMinutes: string;
};

/** SHF-01 to SHF-05: a shift's times, hours, allowance and working days. */
export const shiftSchema = z
  .object({
    name: z.string().trim().min(1, "Enter a name.").max(100, "Use 100 characters or fewer."),
    description: z.string().trim().max(500, "Use 500 characters or fewer."),
    color: tagColor,
    startTime: timeOfDay,
    endTime: timeOfDay,
    fullDayMinutes: hoursAndMinutes(30, "At least 0:30."),
    halfDayMinutes: hoursAndMinutes(1, "More than 0:00."),
    shortfallAllowanceMinutes: z
      .number({ error: "Enter minutes." })
      .int()
      .min(0)
      .max(180, "At most 180 minutes."),
    workingDays: z.array(z.enum(weekDays)).min(1, "Choose at least one day."),
    holidaySetIds: z.array(z.string()),
  })
  .refine((s) => s.startTime !== s.endTime, {
    path: ["endTime"],
    message: "The end time must differ from the start time.",
  })
  .refine((s) => minutes(s.halfDayMinutes) <= minutes(s.fullDayMinutes), {
    path: ["halfDayMinutes"],
    message: "Not more than the full-day hours.",
  })
  .refine((s) => s.shortfallAllowanceMinutes < minutes(s.fullDayMinutes), {
    path: ["shortfallAllowanceMinutes"],
    message: "Less than the full-day hours.",
  }) satisfies z.ZodType<ShiftFormShape>;

export type ShiftFormValues = z.input<typeof shiftSchema>;

/** The shift request from the form's values, with the hours as whole minutes. */
export function toShiftRequest(values: z.output<typeof shiftSchema>): ShiftRequest {
  return {
    ...values,
    fullDayMinutes: minutes(values.fullDayMinutes),
    halfDayMinutes: minutes(values.halfDayMinutes),
  };
}

const isUnique = (values: string[]) => new Set(values).size === values.length;

/** SHF-30, SHF-31: a holiday set's dates appear once each; the multiplier has two decimals. */
export const holidaySetSchema = z
  .object({
    name: z.string().trim().min(1, "Enter a name.").max(100, "Use 100 characters or fewer."),
    description: z.string().trim().max(500, "Use 500 characters or fewer."),
    payMultiplier: z
      .number({ error: "Enter a multiplier." })
      .min(1, "At least 1.00.")
      .max(10, "At most 10.00.")
      // Compared with a tolerance, because 1.1 * 100 is 110.00000000000001 in floating point.
      .refine((n) => Math.abs(n * 100 - Math.round(n * 100)) < 1e-6, "Use at most two decimals."),
    holidays: z
      .array(
        z.object({
          date: isoDate,
          name: z.string().trim().min(1, "Enter a name.").max(100, "Use 100 characters or fewer."),
        }),
      )
      .max(200),
    shiftIds: z.array(z.string()),
  })
  // An empty row already says "Pick a date."; only filled dates can repeat.
  .refine((s) => isUnique(s.holidays.map((h) => h.date).filter((d) => d !== "")), {
    path: ["holidays"],
    message: "A date appears at most once in a set.",
  }) satisfies z.ZodType<HolidaySetRequest>;

export type HolidaySetFormValues = z.input<typeof holidaySetSchema>;

/** SHF-20, SHF-22: a shift from a date for chosen people. */
/** Whom "change shift" selects (SHF-23): chosen people, or everyone current in a department or company. */
const shiftTargets = ["people", "department", "company"] as const;

// The request with the target the person chooses and one field per target, all kept as text.
type ChangeShiftFormShape = Omit<
  ChangeShiftRequest,
  "employeeIds" | "departmentId" | "companyId"
> & {
  target: (typeof shiftTargets)[number];
  employeeIds: string[];
  departmentId: string;
  companyId: string;
};

export const changeShiftSchema = z
  .object({
    shiftId: z.string({ error: "Choose a shift." }).min(1, "Choose a shift."),
    startsOn: isoDate,
    target: z.enum(shiftTargets),
    employeeIds: z.array(z.string()).max(500),
    departmentId: z.string(),
    companyId: z.string(),
    note: z.string().trim().max(500, "Use 500 characters or fewer."),
  })
  .superRefine((values, context) => {
    const missing = {
      people: values.employeeIds.length === 0 && {
        path: "employeeIds",
        message: "Choose at least one person.",
      },
      department: values.departmentId === "" && {
        path: "departmentId",
        message: "Choose a department.",
      },
      company: values.companyId === "" && { path: "companyId", message: "Choose a company." },
    }[values.target];
    if (missing !== false) {
      context.addIssue({ code: "custom", path: [missing.path], message: missing.message });
    }
  }) satisfies z.ZodType<ChangeShiftFormShape>;

/** The request from the form: only the chosen target is sent, and the API expands it (SHF-23). */
export function toChangeShiftRequest({
  target,
  employeeIds,
  departmentId,
  companyId,
  ...rest
}: z.output<typeof changeShiftSchema>): ChangeShiftRequest {
  return {
    ...rest,
    employeeIds: target === "people" ? employeeIds : null,
    departmentId: target === "department" ? departmentId : null,
    companyId: target === "company" ? companyId : null,
  };
}

export type ChangeShiftFormValues = z.input<typeof changeShiftSchema>;
