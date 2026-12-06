import { describe, expect, it } from "vitest";
import { CompleteSetupRequestCurrency } from "@/lib/api/generated/model/completeSetupRequestCurrency";
import { currencyOptions } from "./currency-options";

describe("currencyOptions (08-self-hosting.md §6.2)", () => {
  it("offers exactly the server's currencies, each once", () => {
    const values = currencyOptions.map((option) => option.value);
    expect(values).toEqual(Object.values(CompleteSetupRequestCurrency));
    expect(new Set(values).size).toBe(values.length);
  });

  it("names each currency and keeps its code in the label", () => {
    expect(currencyOptions.find((option) => option.value === "USD")?.label).toBe("US Dollar (USD)");
    expect(currencyOptions.every((option) => option.label.endsWith(`(${option.value})`))).toBe(
      true,
    );
  });
});
