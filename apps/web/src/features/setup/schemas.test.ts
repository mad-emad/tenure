import { describe, expect, it } from "vitest";
import { setupCodeSchema, setupSchema } from "./schemas";

const valid = {
  organizationName: "Northwind Studio",
  timeZone: "Europe/Berlin",
  currency: "EUR",
  companyLegalName: "Northwind Studio GmbH",
  adminName: "Maya Lindqvist",
  adminEmail: "maya@example.com",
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
    [{ currency: "EURO" }, "currency"],
    [{ currency: "E1R" }, "currency"],
    [{ companyLegalName: "A" }, "companyLegalName"],
    [{ companyLegalName: "a".repeat(151) }, "companyLegalName"],
    [{ adminName: "" }, "adminName"],
    [{ adminName: "a".repeat(101) }, "adminName"],
    [{ adminEmail: "maya" }, "adminEmail"],
    [{ password: "short", confirmPassword: "short" }, "password"],
    [{ confirmPassword: "another password" }, "confirmPassword"],
  ])("rejects %j on %s", (change, path) => {
    expect(setupSchema.safeParse({ ...valid, ...change }).error?.issues[0]?.path).toEqual([path]);
  });

  it("takes a currency code in any case and sends it in capitals", () => {
    expect(setupSchema.safeParse({ ...valid, currency: " eur " }).data?.currency).toBe("EUR");
  });

  it("needs a setup code", () => {
    expect(setupCodeSchema.safeParse({ code: "  " }).success).toBe(false);
    expect(setupCodeSchema.safeParse({ code: "ABCD-EFGH-JKMN-PQRS-TVWX" }).success).toBe(true);
  });
});
