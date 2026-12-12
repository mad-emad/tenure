import { readFileSync } from "node:fs";
import { fileURLToPath } from "node:url";
import { expect, it } from "vitest";
import { type ChartColor, chartColor } from "./chart-types";

const colors: ChartColor[] = [
  "chart-1",
  "chart-2",
  "chart-3",
  "chart-4",
  "chart-5",
  "chart-6",
  "chart-7",
  "chart-8",
  "success",
  "warning",
  "danger",
  "info",
  "neutral",
];

const css = readFileSync(fileURLToPath(new URL("../../app/globals.css", import.meta.url)), "utf8");
// The light theme's raw tokens: everything before the first `@theme` block, which the browser sees.
const emitted = css.slice(0, css.indexOf("@theme"));

it("reads only tokens the browser actually receives", () => {
  for (const color of colors) {
    const name = /var\((--[\w-]+)\)/.exec(chartColor(color))?.[1];
    expect(name, color).toBeDefined();
    expect(emitted, `${String(name)} for ${color}`).toContain(`${String(name)}:`);
  }
});

it("wraps the raw HSL token in hsl()", () => {
  expect(chartColor("chart-3")).toBe("hsl(var(--chart-3))");
  expect(chartColor("success")).toBe("hsl(var(--success-foreground))");
});
