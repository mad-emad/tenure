import { expect, it } from "vitest";
import { describeEvent, describeChange } from "./format";
it("keeps the historical actor and record label", () => {
  expect(
    describeEvent({
      actorName: "Sara Ruiz",
      action: "expense-request.approved",
      entityType: "expense-request",
      entityLabel: "Client visit",
    }),
  ).toBe("Sara Ruiz approved expense request “Client visit”");
});
it("never renders sensitive values, even if present", () => {
  expect(describeChange({ field: "basicSalary", sensitive: true, from: "123", to: "456" })).toBe(
    "basic salary changed",
  );
  expect(describeChange({ field: "jobTitle", sensitive: false, from: null, to: "Engineer" })).toBe(
    "job title: — → Engineer",
  );
});
