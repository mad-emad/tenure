import type { Route } from "next";

/** What the landing page is given: the demo's lifetime, and the home of a visitor in a live demo. */
export type LandingProps = { hours: number; continueHref: Route | null };

/** The quiet line under the page's actions. */
export function demoNote(hours: number): string {
  return `No sign-up. Deleted after ${String(hours)} hours.`;
}
