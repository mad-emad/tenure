import { type Persona, personas } from "../facts";
import type { Box, ScreenName } from "./shots";

// One leave request (Lina's, Dec 29 to 30) as each of the demo's three people sees it. The boxes
// are places on the real screens, in the files' own pixels: what the window shows on a wide
// screen, what it shows on a phone, and where the request is.
export type Stop = {
  person: Persona;
  line: string;
  screen: ScreenName;
  alt: string;
  focus: Box;
  narrow: Box;
  mark: Box;
};

const lines = {
  contributor: "Lina asks for Dec 29 and 30. Her leave page shows the request as Waiting.",
  teamLead:
    "Mateo is her manager. The request arrives in his approvals, between a correction and an expense.",
  hrAdmin:
    "Amara runs the organization. Her dashboard counts it among three leave requests still waiting.",
} as const;

const views: Record<Persona["key"], Omit<Stop, "person" | "line">> = {
  contributor: {
    screen: "linaLeave",
    alt: "Lina's leave page: her balances, and a list of her requests with Dec 29 to 30 marked Waiting.",
    focus: { x: 880, y: 150, width: 1020, height: 734 },
    narrow: { x: 1372, y: 244, width: 514, height: 412 },
    mark: { x: 1405, y: 337, width: 446, height: 79 },
  },
  teamLead: {
    screen: "mateoApprovals",
    alt: "Mateo's approvals: three requests from his team, with Lina's annual leave for Dec 29 to 30 second.",
    focus: { x: 380, y: 228, width: 1100, height: 791 },
    narrow: { x: 396, y: 400, width: 500, height: 360 },
    mark: { x: 397, y: 521, width: 1468, height: 91 },
  },
  hrAdmin: {
    screen: "amaraDashboard",
    alt: "Amara's dashboard: head count, and the decisions waiting across the organization, three of them leave requests.",
    focus: { x: 380, y: 246, width: 1040, height: 748 },
    narrow: { x: 876, y: 244, width: 514, height: 412 },
    mark: { x: 912, y: 334, width: 438, height: 52 },
  },
};

export const stops: readonly Stop[] = personas.map((person) => ({
  person,
  line: lines[person.key],
  ...views[person.key],
}));

/** The areas a person sees, as a short phrase. */
export function areasOf(person: Persona): string {
  return `${person.areas.length === 1 ? "Area" : "Areas"}: ${person.areas.join(", ")}`;
}
