import type { Route } from "next";

// The landing page the owner picked, kept beside today's `/` while it is refined. When it is
// ready it becomes `/`, and this list and the switcher go.
export const landingDesigns = [{ id: "1", name: "Design 1" }] as const;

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
