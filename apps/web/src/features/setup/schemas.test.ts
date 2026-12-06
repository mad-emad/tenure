import { describe, expect, it } from "vitest";
import { setupCodeSchema, setupSchema } from "./schemas";

const valid = {
  organizationName: "Northwind Studio",
  timeZone: "Europe/Berlin",
  currency: "EUR",
  companyName: "Northwind Studio GmbH",
  fullName: "Maya Lindqvist",
  email: "maya@example.com",
  password: "a long password",
  confirmPassword: "a long password",
};

describe("setupSchema (08-self-hosting.md §6.2)", () => {
  it("accepts a complete form", () => {
    expect(setupSchema.safeParse(valid).success).toBe(true);
  });

  it.each([
    [{ organizationName: " A " }, "organizationName"],
    [{ organizationName: "a".repeat(101) }, "organizationName"],
    [{ timeZone: "" }, "timeZone"],
    [{ currency: "eur" }, "currency"],
    [{ companyName: "A" }, "companyName"],
    [{ companyName: "a".repeat(151) }, "companyName"],
    [{ fullName: "" }, "fullName"],
    [{ fullName: "a".repeat(101) }, "fullName"],
    [{ email: "maya" }, "email"],
    [{ password: "short", confirmPassword: "short" }, "password"],
    [{ confirmPassword: "another password" }, "confirmPassword"],
  ])("rejects %j on %s", (change, path) => {
    expect(setupSchema.safeParse({ ...valid, ...change }).error?.issues[0]?.path).toEqual([path]);
  });

  it("needs a setup code", () => {
    expect(setupCodeSchema.safeParse({ code: "  " }).success).toBe(false);
    expect(setupCodeSchema.safeParse({ code: "ABCD-EFGH-JKMN-PQRS-TVWX" }).success).toBe(true);
  });
});
