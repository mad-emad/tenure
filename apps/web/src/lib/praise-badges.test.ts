import { expect, it } from "vitest";
import { praiseBadgeLabel } from "./praise-badges";

it("reads camelCase and PascalCase values and keeps unknown ones", () => {
  expect(praiseBadgeLabel("aboveAndBeyond")).toBe("Above & Beyond");
  expect(praiseBadgeLabel("LeavingALegacy")).toBe("Leaving a Legacy");
  expect(praiseBadgeLabel("SomethingNew")).toBe("SomethingNew");
});
