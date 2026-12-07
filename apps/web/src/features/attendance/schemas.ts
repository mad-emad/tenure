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

const isoDate = z.string().regex(/^\d{4}-\d{2}-\d{2}$/, "Pick a date.");

// The time input gives HH:mm; the API takes a time of day as HH:mm:ss.
const timeOfDay = z
  .string()
  .regex(/^\d{2}:\d{2}(:\d{2})?$/, "Enter a time.")
  .transform((value) => (value.length === 5 ? `${value}:00` : value));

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

/** SHF-01 to SHF-04: a shift's times, hours, allowance and working days. */
export const shiftSchema = z
  .object({
    name: z.string().trim().min(1, "Enter a name.").max(100, "Use 100 characters or fewer."),
    description: z.string().trim().max(500, "Use 500 characters or fewer."),
    color: tagColor,
    startTime: timeOfDay,
    endTime: timeOfDay,
    fullDayMinutes: z.number().int().min(30, "At least 30 minutes.").max(1440),
    halfDayMinutes: z.number().int().min(1, "More than zero.").max(1440),
    shortfallAllowanceMinutes: z.number().int().min(0).max(180, "At most 180 minutes."),
    workingDays: z.array(z.enum(weekDays)).min(1, "Choose at least one day."),
    holidaySetIds: z.array(z.string()),
  })
  .refine((s) => s.startTime !== s.endTime, {
    path: ["endTime"],
    message: "The end time must differ from the start time.",
  })
  .refine((s) => s.halfDayMinutes <= s.fullDayMinutes, {
    path: ["halfDayMinutes"],
    message: "Not more than the full-day hours.",
  })
  .refine((s) => s.shortfallAllowanceMinutes < s.fullDayMinutes, {
    path: ["shortfallAllowanceMinutes"],
    message: "Less than the full-day hours.",
  }) satisfies z.ZodType<ShiftRequest>;

export type ShiftFormValues = z.input<typeof shiftSchema>;

/** SHF-30, SHF-31: a holiday set's dates appear once each; the multiplier has two decimals. */
export const holidaySetSchema = z
  .object({
    name: z.string().trim().min(1, "Enter a name.").max(100, "Use 100 characters or fewer."),
    description: z.string().trim().max(500, "Use 500 characters or fewer."),
    payMultiplier: z
      .number()
      .min(1, "At least 1.00.")
      .max(10, "At most 10.00.")
      .refine((n) => Math.round(n * 100) === n * 100, "Use at most two decimals."),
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
  .refine((s) => new Set(s.holidays.map((h) => h.date)).size === s.holidays.length, {
    path: ["holidays"],
    message: "A date appears at most once in a set.",
  }) satisfies z.ZodType<HolidaySetRequest>;

export type HolidaySetFormValues = z.input<typeof holidaySetSchema>;

/** SHF-20, SHF-22: a shift from a date for chosen people. */
export const changeShiftSchema = z.object({
  shiftId: z.string().min(1, "Choose a shift."),
  startsOn: isoDate,
  employeeIds: z.array(z.string()).min(1, "Choose at least one person.").max(500),
  note: z.string().trim().max(500, "Use 500 characters or fewer."),
}) satisfies z.ZodType<ChangeShiftRequest>;

export type ChangeShiftFormValues = z.input<typeof changeShiftSchema>;
