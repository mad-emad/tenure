import { expect, it } from "vitest";
import { PraiseBadge } from "@/lib/api/generated/model";
import { praiseBadgeOptions, praiseBadges } from "./badges";

it("defines exact PRS-02 labels for all nine badges", () => {
  const values = Object.values(PraiseBadge);
  expect(values).toHaveLength(9);
  expect(praiseBadgeOptions).toHaveLength(9);
  expect(praiseBadges[PraiseBadge.topPerformer].label).toBe("Top Performer");
  expect(praiseBadges[PraiseBadge.aboveAndBeyond].label).toBe("Above & Beyond");
  expect(praiseBadges[PraiseBadge.leavingALegacy].label).toBe("Leaving a Legacy");
  expect(praiseBadges[PraiseBadge.teamPlayer].label).toBe("Team Player");
});

it("has a label for every generated badge value", () => {
  for (const value of Object.values(PraiseBadge)) {
    expect(praiseBadges[value].label).not.toBe(value);
  }
});
