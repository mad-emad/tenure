import { describe, expect, it } from "vitest";
import { demoNote } from "./landing-props";

describe("the line under the landing page's actions", () => {
  it("says how long a demo lives", () => {
    expect(demoNote(4)).toBe("No sign-up. Deleted after 4 hours.");
  });
});
