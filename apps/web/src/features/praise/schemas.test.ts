import { describe, expect, it } from "vitest";
import { PraiseBadge } from "@/lib/api/generated/model";
import { givePraiseSchema } from "./schemas";

describe("givePraiseSchema", () => {
  it("accepts a valid praise payload and trims the message", () => {
    const result = givePraiseSchema.safeParse({
      recipientId: "01960000-0000-7000-8000-000000000001",
      badge: PraiseBadge.teamPlayer,
      message: "  Thanks for the pairing session!  ",
    });
    expect(result.success).toBe(true);
    if (result.success) {
      expect(result.data.message).toBe("Thanks for the pairing session!");
    }
  });

  it("rejects missing recipient, badge, or empty message", () => {
    const result = givePraiseSchema.safeParse({
      recipientId: null,
      badge: null,
      message: "   ",
    });
    expect(result.success).toBe(false);
  });

  it("rejects messages longer than 500 characters", () => {
    const result = givePraiseSchema.safeParse({
      recipientId: "01960000-0000-7000-8000-000000000001",
      badge: PraiseBadge.highFive,
      message: "a".repeat(501),
    });
    expect(result.success).toBe(false);
  });
});
