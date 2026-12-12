import { describe, expect, it } from "vitest";
import { ApiError } from "@/lib/api/problem";
import { isGone } from "./gone";

describe("isGone (NTF-06)", () => {
  it("treats a hidden post like a deleted one", () => {
    expect(isGone(new ApiError(403, { code: "common.forbidden" }))).toBe(true);
    expect(isGone(new ApiError(404, { code: "common.not_found" }))).toBe(true);
  });

  it("leaves every other failure to the error state", () => {
    expect(isGone(new ApiError(500, {}))).toBe(false);
    expect(isGone(new ApiError(409, { code: "common.state_changed" }))).toBe(false);
    expect(isGone(new Error("offline"))).toBe(false);
  });
});
