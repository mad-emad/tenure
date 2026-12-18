import type { Route } from "next";

// The five landing designs being compared. The owner picks one; it becomes `/` and the other
// four, this list and the switcher go.
export const landingDesigns = [
  { id: "1", name: "Roll call" },
  { id: "2", name: "Year" },
  { id: "3", name: "Desk" },
  { id: "4", name: "Cover" },
  { id: "5", name: "Blueprint" },
] as const;

export type LandingDesignId = (typeof landingDesigns)[number]["id"];

export function isLandingDesign(value: string): value is LandingDesignId {
  return landingDesigns.some(({ id }) => id === value);
}

/** What every design is given: the demo's lifetime, and the home of a visitor in a live demo. */
export type LandingProps = { hours: number; continueHref: Route | null };

/** The quiet line under a design's actions. */
export function demoNote(hours: number): string {
  return `No sign-up. Deleted after ${String(hours)} hours.`;
}
