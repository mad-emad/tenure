import { describe, expect, it } from "vitest";
import { TimeType } from "@/lib/api/generated/model";
import { invitationText, optionsOf, personStatus, timeTypeLabels, toPersonOption } from "./labels";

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

describe("invitationText", () => {
  it("PPL-24 names the three invitation states", () => {
    expect(invitationText("notInvited", null)).toBe("Not invited");
    expect(invitationText("sent", "Mar 17, 2027")).toBe("Invitation sent, expires Mar 17, 2027");
    expect(invitationText("expired", null)).toBe("Invitation expired");
    expect(invitationText(null, null)).toBeNull();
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
