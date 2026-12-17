import { describe, expect, it } from "vitest";
import type { GetEmployeeProfileCapabilities } from "@/lib/api/generated/model";
import { menuItems } from "./person-actions";

const nothing: GetEmployeeProfileCapabilities = {
  edit: false,
  changeWorkEmail: false,
  changeReportingManager: false,
  editOwnContact: false,
  invite: false,
  issuePasswordResetLink: false,
  cancelInvitation: false,
  endEmployment: false,
  clearEndDate: false,
  reactivate: false,
  suspendAccess: false,
  restoreAccess: false,
  changeAccountKind: false,
  changeCompensationPermission: false,
  comment: false,
  viewPay: false,
  viewHistory: false,
};

const profileWith = (can: Partial<GetEmployeeProfileCapabilities>) => ({
  endDate: null,
  invitationState: null,
  holdsCompensationPermission: false,
  can: { ...nothing, ...can },
});

describe("the actions menu of a profile", () => {
  it("opens with the person's own contact details, ahead of the admin's actions", () => {
    const groups = menuItems(profileWith({ editOwnContact: true, edit: true }));
    expect(groups[0]?.map((item) => item.label)).toEqual(["Edit contact details", "Edit"]);
  });

  it("leaves contact details out on someone else's profile", () => {
    const labels = menuItems(profileWith({ edit: true, endEmployment: true }))
      .flat()
      .map((item) => item.label);
    expect(labels).toEqual(["Edit", "End employment"]);
  });

  it("has no group when nothing is allowed", () => {
    expect(menuItems(profileWith({}))).toEqual([]);
  });
});
