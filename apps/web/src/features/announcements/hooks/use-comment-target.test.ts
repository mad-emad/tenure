import { describe, expect, it } from "vitest";
import { commentIdFromHash } from "./use-comment-target";

describe("commentIdFromHash", () => {
  it("reads the comment id of a mention link", () => {
    expect(commentIdFromHash("#comment-0190F3A2-7B1C-7D2E-8F3A-1B2C3D4E5F60")).toBe(
      "0190f3a2-7b1c-7d2e-8f3a-1b2c3d4e5f60",
    );
  });

  it("ignores any other fragment", () => {
    expect(commentIdFromHash("")).toBeNull();
    expect(commentIdFromHash("#comments")).toBeNull();
    expect(commentIdFromHash("#comment-not-an-id")).toBeNull();
    expect(commentIdFromHash("#token=abc")).toBeNull();
  });
});
