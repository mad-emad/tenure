import { describe, expect, it } from "vitest";
import {
  changeShiftSchema,
  toHoursAndMinutes,
  toChangeShiftRequest,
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
    for (const payMultiplier of [1.1, 1.15, 2.01, 4.35, 10]) {
      expect(holidaySetSchema.safeParse({ ...set, payMultiplier }).success).toBe(true);
    }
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
  const change = {
    shiftId: "s1",
    startsOn: "2027-03-15",
    target: "people" as const,
    employeeIds: ["e1"],
    departmentId: "",
    companyId: "",
    note: "",
  };

  it("SHF-20 needs a shift, a date and people", () => {
    expect(changeShiftSchema.safeParse(change).success).toBe(true);
    const none = changeShiftSchema.safeParse({ ...change, employeeIds: [] });
    expect(none.error?.issues.map((i) => i.path.join("."))).toEqual(["employeeIds"]);
  });

  it("SHF-23 sends only the chosen target", () => {
    expect(toChangeShiftRequest(changeShiftSchema.parse(change))).toMatchObject({
      employeeIds: ["e1"],
      departmentId: null,
      companyId: null,
    });
    const department = { ...change, target: "department" as const, departmentId: "d1" };
    expect(toChangeShiftRequest(changeShiftSchema.parse(department))).toMatchObject({
      employeeIds: null,
      departmentId: "d1",
      companyId: null,
    });
    const company = { ...change, target: "company" as const, companyId: "c1" };
    expect(toChangeShiftRequest(changeShiftSchema.parse(company))).toMatchObject({
      employeeIds: null,
      departmentId: null,
      companyId: "c1",
    });
  });

  it("SHF-23 needs the department or company it targets", () => {
    const department = changeShiftSchema.safeParse({ ...change, target: "department" });
    const company = changeShiftSchema.safeParse({ ...change, target: "company" });
    expect(department.error?.issues.map((i) => i.message)).toEqual(["Choose a department."]);
    expect(company.error?.issues.map((i) => i.message)).toEqual(["Choose a company."]);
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
