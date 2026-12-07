import { describe, expect, it } from "vitest";
import {
  aboutTextsSchema,
  assignPeopleSchema,
  boardMemberSchema,
  boardRoleLabel,
  companySchema,
  departmentSchema,
  milestoneSchema,
  settingsSchema,
  todayIn,
} from "./schemas";

describe("departmentSchema", () => {
  it("ORG-20 trims the name", () => {
    expect(departmentSchema.parse({ name: "  Research ", description: "" }).name).toBe("Research");
  });

  it("ORG-20 rejects a name of only spaces", () => {
    expect(departmentSchema.safeParse({ name: "   ", description: "" }).success).toBe(false);
  });

  it("ORG-20 rejects a description over 500 characters", () => {
    const description = "a".repeat(501);
    expect(departmentSchema.safeParse({ name: "Research", description }).success).toBe(false);
  });
});

describe("settingsSchema", () => {
  const valid = {
    name: "Northstar Labs",
    timeZone: "America/New_York",
    currency: "USD",
    employeeNumberPrefix: "nsl-",
  };

  it("ORG-05 stores the prefix upper-case", () => {
    expect(settingsSchema.parse(valid).employeeNumberPrefix).toBe("NSL-");
  });

  it.each(["EMP_", "TOO-LONG-PRE", "  "])("ORG-05 rejects the prefix %j", (prefix) => {
    expect(settingsSchema.safeParse({ ...valid, employeeNumberPrefix: prefix }).success).toBe(
      false,
    );
  });

  it("ORG-04 rejects a currency outside the list", () => {
    expect(settingsSchema.safeParse({ ...valid, currency: "XYZ" }).success).toBe(false);
  });

  it("ORG-02 rejects an empty name", () => {
    expect(settingsSchema.safeParse({ ...valid, name: " " }).success).toBe(false);
  });
});

describe("companySchema", () => {
  const empty = {
    name: "Northwind",
    legalName: "",
    registrationNumber: "",
    parentCompanyId: null,
    establishedOn: null,
    businessType: "",
    sector: "",
    businessDescription: "",
    country: "",
    region: "",
    city: "",
    address: "",
    postalCode: "",
  };
  const schema = companySchema("2026-12-07");

  it("ORG-10 needs only a name", () => {
    expect(schema.safeParse(empty).success).toBe(true);
  });

  it("ORG-10 accepts today and refuses tomorrow as the date of establishment", () => {
    expect(schema.safeParse({ ...empty, establishedOn: "2026-12-07" }).success).toBe(true);
    expect(schema.safeParse({ ...empty, establishedOn: "2026-12-08" }).success).toBe(false);
  });

  it("ORG-10 limits the nature of business to 100 characters", () => {
    const businessDescription = "a".repeat(101);
    expect(schema.safeParse({ ...empty, businessDescription }).success).toBe(false);
  });
});

describe("todayIn", () => {
  it("reads the date in the organization's time zone", () => {
    const lateEvening = new Date("2026-12-08T02:00:00Z");
    expect(todayIn("America/New_York", lateEvening)).toBe("2026-12-07");
    expect(todayIn("Asia/Dubai", lateEvening)).toBe("2026-12-08");
  });
});

describe("milestoneSchema", () => {
  const schema = milestoneSchema(2026);

  it.each([
    [1800, true],
    [2027, true],
    [1799, false],
    [2028, false],
  ])("ORG-42 year %i is allowed: %s", (year, allowed) => {
    expect(schema.safeParse({ year, title: "Founded", description: "" }).success).toBe(allowed);
  });

  it("ORG-42 asks for a year when the field is cleared", () => {
    const result = schema.safeParse({ year: null, title: "Founded", description: "" });
    expect(result.error?.issues[0]?.message).toBe("Enter a year.");
  });
});

describe("aboutTextsSchema", () => {
  it("ORG-41 limits the hero text to 2,000 characters", () => {
    const texts = { heroText: "a".repeat(2001), missionText: "", valuesText: "" };
    expect(aboutTextsSchema.safeParse(texts).success).toBe(false);
  });
});

describe("boardMemberSchema", () => {
  it("ORG-43 accepts the listed roles only", () => {
    expect(boardMemberSchema.safeParse({ name: "Ann", role: "chairman" }).success).toBe(true);
    expect(boardMemberSchema.safeParse({ name: "Ann", role: "treasurer" }).success).toBe(false);
  });

  it("ORG-43 labels each role", () => {
    expect(boardRoleLabel("viceChairman")).toBe("Vice chairman");
    expect(boardRoleLabel("ceo")).toBe("CEO");
  });
});

describe("assignPeopleSchema", () => {
  it("ORG-22 needs at least one person", () => {
    expect(assignPeopleSchema.safeParse({ employeeIds: [] }).success).toBe(false);
    expect(assignPeopleSchema.safeParse({ employeeIds: ["a"] }).success).toBe(true);
  });
});
