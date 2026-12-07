import { describe, expect, it } from "vitest";
import {
  chosenManager,
  contactSchema,
  editPersonSchema,
  toUpdateRequest,
  endEmploymentSchema,
  newPersonSchema,
  type NewPersonValues,
  reactivateSchema,
  workEmailSchema,
} from "./schemas";

const person: NewPersonValues = {
  name: "  Nia Newcomer ",
  workEmail: " nia@example.com ",
  companyId: "c1",
  departmentId: "",
  reportingManagerId: null,
  jobTitle: "",
  joiningDate: "2027-03-15",
  workType: "permanent",
  timeType: "fullTime",
  noticePeriod: "none",
  workLocation: "",
  gender: "",
  dateOfBirth: null,
  nationality: "",
  maritalStatus: "",
  phone: "",
  personalEmail: "",
  address: "",
  emergencyContactName: "",
  emergencyContactPhone: "",
  emergencyContactRelation: "",
  shiftId: "s1",
  sendInvitation: true,
};

describe("newPersonSchema", () => {
  it("PPL-30 trims text and turns empty choices into null", () => {
    const parsed = newPersonSchema.parse(person);
    expect(parsed.name).toBe("Nia Newcomer");
    expect(parsed.workEmail).toBe("nia@example.com");
    expect(parsed.departmentId).toBeNull();
    expect(parsed.gender).toBeNull();
    expect(parsed.maritalStatus).toBeNull();
  });

  it("PPL-30 requires the name, work email, company, joining date and shift", () => {
    const result = newPersonSchema.safeParse({
      ...person,
      name: " ",
      workEmail: "",
      companyId: "",
      joiningDate: null,
      shiftId: "",
    });
    expect(result.success).toBe(false);
    const paths = result.error?.issues.map((issue) => issue.path[0]);
    expect(paths).toEqual(
      expect.arrayContaining(["name", "workEmail", "companyId", "joiningDate", "shiftId"]),
    );
  });

  it("PPL-02 rejects a phone with letters and a malformed personal email", () => {
    const result = newPersonSchema.safeParse({
      ...person,
      phone: "call me",
      personalEmail: "not-an-email",
    });
    expect(result.error?.issues.map((issue) => issue.path[0])).toEqual(["phone", "personalEmail"]);
  });
});

describe("editPersonSchema", () => {
  it("PPL-04 ignores the work email and shift and leaves them out of the request", () => {
    const parsed = editPersonSchema.parse({
      ...person,
      workEmail: "",
      shiftId: "",
      departmentId: "none",
    });
    const request = toUpdateRequest(parsed);
    expect(request.departmentId).toBeNull();
    expect(Object.keys(request)).not.toContain("workEmail");
    expect(Object.keys(request)).not.toContain("shiftId");
    expect(Object.keys(request)).not.toContain("sendInvitation");
  });
});

describe("contactSchema", () => {
  it("PPL-03 accepts empty contact fields", () => {
    expect(
      contactSchema.safeParse({
        phone: "",
        personalEmail: "",
        address: "",
        emergencyContactName: "",
        emergencyContactPhone: "+1 (202) 555-0100",
        emergencyContactRelation: "",
      }).success,
    ).toBe(true);
  });
});

describe("workEmailSchema", () => {
  it("PPL-05 needs a valid address", () => {
    expect(workEmailSchema.safeParse({ workEmail: "nobody" }).success).toBe(false);
  });
});

describe("endEmploymentSchema", () => {
  it("PPL-80 needs a last working day and a reason, and keeps a note to 500 characters", () => {
    const result = endEmploymentSchema.safeParse({
      endDate: null,
      reason: undefined,
      note: "a".repeat(501),
      reassignments: [],
    });
    expect(result.error?.issues.map((issue) => issue.path[0])).toEqual([
      "endDate",
      "reason",
      "note",
    ]);
  });

  it("PPL-81 sends no manager as null and leaves out the reports that keep theirs", () => {
    const parsed = endEmploymentSchema.parse({
      endDate: "2027-03-31",
      reason: "resigned",
      note: "",
      reassignments: [
        { employeeId: "r1", reportingManagerId: "none" },
        { employeeId: "r2", reportingManagerId: "keep" },
        { employeeId: "r3", reportingManagerId: "m1" },
      ],
    });
    expect(parsed.reassignments).toEqual([
      { employeeId: "r1", reportingManagerId: null },
      { employeeId: "r3", reportingManagerId: "m1" },
    ]);
  });
});

describe("chosenManager", () => {
  it.each([
    ["keep", null],
    ["none", null],
    ["", null],
    [null, null],
    [undefined, null],
    ["m1", "m1"],
  ])("PPL-81 shows %s in the picker as %s", (value, expected) => {
    expect(chosenManager(value)).toBe(expected);
  });
});

describe("reactivateSchema", () => {
  it("PPL-85 needs a joining date, a shift and a company", () => {
    const result = reactivateSchema.safeParse({
      joiningDate: "",
      shiftId: "",
      companyId: "",
      departmentId: null,
      jobTitle: "",
      reportingManagerId: null,
    });
    expect(result.error?.issues.map((issue) => issue.path[0])).toEqual([
      "joiningDate",
      "shiftId",
      "companyId",
    ]);
  });
});
