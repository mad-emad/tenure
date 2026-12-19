import { expect, it } from "vitest";
import { chartColor } from "@/components/shared/chart-types";
import { signInSeries } from "./sign-in-series";

it("draws sign-ins in the success colour and absences in the danger colour", () => {
  expect(signInSeries.map(({ key, label, color }) => [key, label, chartColor(color)])).toEqual([
    ["count", "Sign-ins", "hsl(var(--success-foreground))"],
    ["absent", "Absent", "hsl(var(--danger-foreground))"],
  ]);
});
