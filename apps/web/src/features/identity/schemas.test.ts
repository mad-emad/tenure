import { describe, expect, it } from "vitest";
import {
  changePasswordSchema,
  forgotPasswordSchema,
  newPasswordSchema,
  signInSchema,
} from "./schemas";

const long = "a".repeat(129);

describe("signInSchema", () => {
  it("accepts an email and a password", () => {
    expect(signInSchema.safeParse({ email: " maya@example.com ", password: "x" }).data?.email).toBe(
      "maya@example.com",
    );
  });

  it.each([
    [{ email: "", password: "x" }, "email"],
    [{ email: "not-an-email", password: "x" }, "email"],
    [{ email: "maya@example.com", password: "" }, "password"],
    [{ email: "maya@example.com", password: long }, "password"],
  ])("rejects %j on %s", (value, path) => {
    expect(signInSchema.safeParse(value).error?.issues[0]?.path).toEqual([path]);
  });
});

describe("forgotPasswordSchema", () => {
  it("needs a valid email", () => {
    expect(forgotPasswordSchema.safeParse({ email: "maya@example.com" }).success).toBe(true);
    expect(forgotPasswordSchema.safeParse({ email: "maya" }).success).toBe(false);
  });
});

describe("newPasswordSchema (04-security.md SEC-15)", () => {
  it("accepts 10 to 128 characters with no composition rules", () => {
    expect(
      newPasswordSchema.safeParse({ password: "aaaaaaaaaa", confirmPassword: "aaaaaaaaaa" })
        .success,
    ).toBe(true);
  });

  it.each([
    [{ password: "short", confirmPassword: "short" }, "password"],
    [{ password: long, confirmPassword: long }, "password"],
    [{ password: "aaaaaaaaaa", confirmPassword: "aaaaaaaaab" }, "confirmPassword"],
  ])("rejects %j on %s", (value, path) => {
    expect(newPasswordSchema.safeParse(value).error?.issues[0]?.path).toEqual([path]);
  });
});

describe("changePasswordSchema", () => {
  it("needs the current password", () => {
    const result = changePasswordSchema.safeParse({
      currentPassword: "",
      newPassword: "aaaaaaaaaa",
      confirmPassword: "aaaaaaaaaa",
    });
    expect(result.error?.issues[0]?.path).toEqual(["currentPassword"]);
  });

  it("needs the confirmation to match the new password", () => {
    const result = changePasswordSchema.safeParse({
      currentPassword: "old",
      newPassword: "aaaaaaaaaa",
      confirmPassword: "aaaaaaaaab",
    });
    expect(result.error?.issues[0]?.path).toEqual(["confirmPassword"]);
  });

  it("accepts a valid change", () => {
    expect(
      changePasswordSchema.safeParse({
        currentPassword: "old",
        newPassword: "aaaaaaaaaa",
        confirmPassword: "aaaaaaaaaa",
      }).success,
    ).toBe(true);
  });
});
