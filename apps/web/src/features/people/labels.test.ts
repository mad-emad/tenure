import { describe, expect, it } from "vitest";
import { TimeType } from "@/lib/api/generated/model";
import {
  invitationText,
  listStatus,
  optionsOf,
  personStatus,
  timeTypeLabels,
  toPersonOption,
} from "./labels";

describe("personStatus", () => {
  it("PPL-45 shows suspended access over Active", () => {
    expect(personStatus("active", true)).toBe("accessSuspended");
    expect(personStatus("active", false)).toBe("active");
  });

  it("PPL-44 keeps Invited and Ended as they are", () => {
    expect(personStatus("invited", false)).toBe("invited");
    expect(personStatus("ended", true)).toBe("ended");
  });
});

describe("listStatus", () => {
  const active = { state: "active", accessSuspended: false, leavingOn: null } as const;

  it("shows an Active person with a last day ahead as Leaving", () => {
    expect(listStatus({ ...active, leavingOn: "2026-12-24" })).toBe("leaving");
    expect(listStatus(active)).toBe("active");
  });

  it("keeps suspended access and Ended over Leaving", () => {
    expect(listStatus({ ...active, accessSuspended: true, leavingOn: "2026-12-24" })).toBe(
      "accessSuspended",
    );
    expect(listStatus({ state: "ended", accessSuspended: false, leavingOn: "2026-11-01" })).toBe(
      "ended",
    );
  });
});

describe("invitationText", () => {
  it("PPL-24 names the three invitation states", () => {
    expect(invitationText("notInvited")).toBe("Not invited");
    expect(invitationText("sent")).toBe("Invitation sent");
    expect(invitationText("expired")).toBe("Invitation expired");
    expect(invitationText(null)).toBeNull();
  });
});

describe("optionsOf", () => {
  it("lists the values in label order", () => {
    expect(optionsOf(TimeType, timeTypeLabels)).toEqual([
      { value: "fullTime", label: "Full time" },
      { value: "partTime", label: "Part time" },
    ]);
  });
});

describe("toPersonOption", () => {
  it("shows the job title, or the email when there is none", () => {
    const card = {
      id: "p1",
      name: "Sam Staff",
      jobTitle: "",
      departmentName: null,
      workEmail: "sam@example.com",
      pictureUrl: null,
    };
    expect(toPersonOption(card).secondary).toBe("sam@example.com");
    expect(toPersonOption({ ...card, jobTitle: "Analyst" }).secondary).toBe("Analyst");
  });
});
