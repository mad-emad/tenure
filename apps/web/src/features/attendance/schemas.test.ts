import { describe, expect, it } from "vitest";
import {
  changeShiftSchema,
  toHoursAndMinutes,
  toShiftRequest,
  correctionSchema,
  editDaySchema,
  holidaySetSchema,
  markFullDaySchema,
  rejectSchema,
  shiftSchema,
} from "./schemas";

const shift = {
  name: "Day shift",
  description: "",
  color: "blue" as const,
  startTime: "09:00",
  endTime: "17:00",
  fullDayMinutes: "8:00",
  halfDayMinutes: "4:00",
  shortfallAllowanceMinutes: 15,
  workingDays: ["monday" as const],
  holidaySetIds: [],
};

describe("correctionSchema", () => {
  const correction = {
    date: "2027-03-08",
    checkInDate: "2027-03-08",
    checkInTime: "09:00",
    checkOutDate: "2027-03-08",
    checkOutTime: "17:30",
    reason: "Forgot to check out.",
  };

  it("ATT-50 sends times as HH:mm:ss", () => {
    const parsed = correctionSchema.parse(correction);
    expect([parsed.checkInTime, parsed.checkOutTime]).toEqual(["09:00:00", "17:30:00"]);
  });

  it("ATT-50 needs a reason of at least 5 characters", () => {
    expect(correctionSchema.safeParse({ ...correction, reason: "  late " }).success).toBe(false);
  });
});

describe("rejectSchema", () => {
  it("ATT-54 a rejection needs a note", () => {
    expect(rejectSchema.safeParse({ note: "   " }).success).toBe(false);
    expect(rejectSchema.parse({ note: " Not on site. " }).note).toBe("Not on site.");
  });
});

describe("editDaySchema", () => {
  it("ATT-40 accepts no punches, which clears the day, with a reason", () => {
    expect(editDaySchema.safeParse({ punches: [], reason: "Wrong person." }).success).toBe(true);
  });

  it("ATT-40 refuses more than 20 punches", () => {
    const punch = { kind: "checkIn" as const, date: "2027-03-08", time: "09:00" };
    const punches = Array.from({ length: 21 }, () => punch);
    expect(editDaySchema.safeParse({ punches, reason: "Too many." }).success).toBe(false);
  });
});

describe("markFullDaySchema", () => {
  it("ATT-42 needs at least one person", () => {
    const empty = { date: "2027-03-08", employeeIds: [], replaceExisting: false };
    expect(markFullDaySchema.safeParse(empty).success).toBe(false);
  });
});

describe("shiftSchema", () => {
  it("SHF-01 accepts an overnight shift and refuses equal start and end", () => {
    expect(shiftSchema.safeParse({ ...shift, startTime: "22:00", endTime: "06:00" }).success).toBe(
      true,
    );
    expect(shiftSchema.safeParse({ ...shift, endTime: "09:00" }).success).toBe(false);
  });

  it("SHF-03 takes hours and minutes and sends whole minutes", () => {
    const parsed = toShiftRequest(shiftSchema.parse({ ...shift, fullDayMinutes: " 7:45 " }));
    expect([parsed.fullDayMinutes, parsed.halfDayMinutes]).toEqual([465, 240]);
    expect(shiftSchema.safeParse({ ...shift, fullDayMinutes: "0:20" }).success).toBe(false);
    expect(shiftSchema.safeParse({ ...shift, fullDayMinutes: "8h" }).success).toBe(false);
  });

  it("SHF-03 the half-day minimum is not more than the full-day hours", () => {
    expect(shiftSchema.safeParse({ ...shift, halfDayMinutes: "8:01" }).success).toBe(false);
  });

  it("SHF-04 the allowance is 0 to 180 and less than the full day", () => {
    expect(shiftSchema.safeParse({ ...shift, shortfallAllowanceMinutes: 181 }).success).toBe(false);
    const short = {
      ...shift,
      fullDayMinutes: 60,
      halfDayMinutes: 30,
      shortfallAllowanceMinutes: 60,
    };
    expect(shiftSchema.safeParse(short).success).toBe(false);
  });

  it("SHF-05 needs a working day", () => {
    expect(shiftSchema.safeParse({ ...shift, workingDays: [] }).success).toBe(false);
  });
});

describe("holidaySetSchema", () => {
  const set = { name: "Holidays", description: "", payMultiplier: 1.5, holidays: [], shiftIds: [] };

  it("SHF-31 the multiplier is 1.00 to 10.00 with two decimals", () => {
    expect(holidaySetSchema.safeParse(set).success).toBe(true);
    expect(holidaySetSchema.safeParse({ ...set, payMultiplier: 1.255 }).success).toBe(false);
    expect(holidaySetSchema.safeParse({ ...set, payMultiplier: 0.5 }).success).toBe(false);
  });

  it("SHF-30 a date appears once in a set", () => {
    const holiday = { date: "2027-05-03", name: "Spring Day" };
    expect(holidaySetSchema.safeParse({ ...set, holidays: [holiday, holiday] }).success).toBe(
      false,
    );
  });

  it("SHF-30 two empty rows are not a repeated date", () => {
    const empty = { date: "", name: "" };
    const result = holidaySetSchema.safeParse({ ...set, holidays: [empty, empty] });
    const messages = result.error?.issues.map((i) => i.message) ?? [];
    expect(messages).not.toContain("A date appears at most once in a set.");
  });
});

describe("changeShiftSchema", () => {
  it("SHF-20 needs a shift, a date and people", () => {
    const change = { shiftId: "s1", startsOn: "2027-03-15", employeeIds: ["e1"], note: "" };
    expect(changeShiftSchema.safeParse(change).success).toBe(true);
    expect(changeShiftSchema.safeParse({ ...change, employeeIds: [] }).success).toBe(false);
  });
});

describe("toHoursAndMinutes", () => {
  it("SHF-03 shows stored minutes as hours and minutes", () => {
    expect([toHoursAndMinutes(480), toHoursAndMinutes(245), toHoursAndMinutes(30)]).toEqual([
      "8:00",
      "4:05",
      "0:30",
    ]);
  });
});
