import { readFileSync } from "node:fs";
import { join } from "node:path";
import { describe, expect, it } from "vitest";

// 10-interface.md UI-05 and A11Y-05, 07-testing.md TEST-46: the token pairs reach their contrast
// in both themes, computed from the stylesheet. `input` and `border` are the exception of UI-70.

const css = readFileSync(join(import.meta.dirname, "..", "app", "globals.css"), "utf8");

function tokens(selector: string): Map<string, string> {
  const start = css.indexOf(`${selector} {`);
  const block = css.slice(start, css.indexOf("}", start));
  return new Map(
    [...block.matchAll(/--([a-z0-9-]+):\s*([^;]+);/g)].map((match) => [
      match[1] ?? "",
      match[2] ?? "",
    ]),
  );
}

const themes = { light: tokens(":root"), dark: tokens(".dark") };

function rgb(triplet: string): [number, number, number] {
  const [h = 0, s = 0, l = 0] = triplet.replaceAll("%", "").split(/\s+/).map(Number);
  const sat = s / 100;
  const light = l / 100;
  const k = (n: number) => (n + h / 30) % 12;
  const a = sat * Math.min(light, 1 - light);
  const f = (n: number) => light - a * Math.max(-1, Math.min(k(n) - 3, Math.min(9 - k(n), 1)));
  return [f(0), f(8), f(4)];
}

const channel = (value: number) =>
  value <= 0.03928 ? value / 12.92 : ((value + 0.055) / 1.055) ** 2.4;

function luminance(triplet: string): number {
  const [r, g, b] = rgb(triplet).map(channel);
  return 0.2126 * (r ?? 0) + 0.7152 * (g ?? 0) + 0.0722 * (b ?? 0);
}

function contrast(a: string, b: string): number {
  const [high, low] = [luminance(a), luminance(b)].toSorted((x, y) => y - x);
  return ((high ?? 0) + 0.05) / ((low ?? 0) + 0.05);
}

const tones = ["success", "warning", "info", "danger", "neutral"];

// Every text role on every surface it is written on: the page, the card, the quiet `muted`
// panels and the status tints (10-interface.md section 2.7).
const textPairs: [string, string][] = [
  ...tones.flatMap((tone): [string, string][] => [
    [`${tone}-foreground`, `${tone}-subtle`],
    [`${tone}-foreground`, "background"],
    [`${tone}-foreground`, "card"],
    [`${tone}-foreground`, "muted"],
    [`${tone}-foreground`, "sidebar-accent"],
  ]),
  ["muted-foreground", "card"],
  ["muted-foreground", "sidebar-accent"],
  ["primary", "card"],
  ["foreground", "muted"],
  ["foreground", "sidebar-accent"],
  ["foreground", "background"],
  ["card-foreground", "card"],
  ["popover-foreground", "popover"],
  ["muted-foreground", "background"],
  ["muted-foreground", "muted"],
  ["primary-foreground", "primary"],
  ["secondary-foreground", "secondary"],
  ["accent-foreground", "accent"],
  ["destructive-foreground", "destructive"],
  ["sidebar-foreground", "sidebar"],
];

const markPairs: [string, string][] = [
  ["ring", "background"],
  ["sidebar-ring", "sidebar"],
];

describe.each(Object.entries(themes))("the %s theme", (_, values) => {
  const value = (name: string) => {
    const found = values.get(name);
    expect(found, `--${name} is defined`).toBeDefined();
    return found ?? "";
  };

  it.each(textPairs)("%s on %s reaches 4.5:1", (text, surface) => {
    expect(contrast(value(text), value(surface))).toBeGreaterThanOrEqual(4.5);
  });

  it.each(markPairs)("%s on %s reaches 3:1", (mark, surface) => {
    expect(contrast(value(mark), value(surface))).toBeGreaterThanOrEqual(3);
  });
});

// The glass of menus and popovers (UI-52): the dark `glass` at 88% over the page, worst over a
// white page, with the hover fill (the text colour at 10%) on top. Text keeps 4.5:1 on both.
const glass = {
  ...Object.fromEntries(themes.dark),
  ...Object.fromEntries(tokens(".surface-glass")),
};

type Rgb = [number, number, number];

function srgb(triplet: string): Rgb {
  return rgb(triplet.split("/")[0]?.trim() ?? "");
}

function over(top: Rgb, alpha: number, below: Rgb): Rgb {
  const mix = (index: 0 | 1 | 2) => top[index] * alpha + below[index] * (1 - alpha);
  return [mix(0), mix(1), mix(2)];
}

const relative = (color: Rgb) => {
  const [r, g, b] = color.map(channel);
  return 0.2126 * (r ?? 0) + 0.7152 * (g ?? 0) + 0.0722 * (b ?? 0);
};

const ratio = (a: Rgb, b: Rgb) => {
  const [high, low] = [relative(a), relative(b)].toSorted((x, y) => y - x);
  return ((high ?? 0) + 0.05) / ((low ?? 0) + 0.05);
};

const glassValue = (name: string) => glass[name] ?? "";

describe("the glass of menus", () => {
  const value = glassValue;
  const pages = {
    white: srgb(themes.light.get("background") ?? ""),
    dark: srgb(themes.dark.get("background") ?? ""),
  };

  it.each(Object.entries(pages))("keeps its text readable over a %s page", (_, page) => {
    const panel = over(srgb(value("glass")), 0.88, page);
    const hover = over(srgb(value("foreground")), 0.1, panel);
    for (const text of ["foreground", "muted-foreground", "danger-foreground"]) {
      expect(ratio(srgb(value(text)), panel), `${text} on the glass`).toBeGreaterThanOrEqual(4.5);
      expect(
        ratio(srgb(value(text)), hover),
        `${text} under the hover fill`,
      ).toBeGreaterThanOrEqual(4.5);
    }
    expect(ratio(srgb(value("ring")), panel), "ring on the glass").toBeGreaterThanOrEqual(3);
  });
});

describe("contrast", () => {
  it("measures black on white as 21:1", () => {
    expect(contrast("0 0% 0%", "0 0% 100%")).toBeCloseTo(21, 5);
  });
});
