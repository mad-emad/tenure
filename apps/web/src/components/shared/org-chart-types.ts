import type { Route } from "next";
import type { UserCellPerson } from "./user-cell";

/** One person on the org chart: the directory card fields and their direct reports (ORG-36). */
export type OrgNode = {
  id: string;
  /** `secondary` is the job title. */
  person: UserCellPerson;
  department: string | null;
  href?: Route;
  /** The number of direct reports, which may differ from `reports` under a filter (ORG-37). */
  directReports: number;
  reports: OrgNode[];
};

/** "2 direct reports", or null for someone with none. */
export function reportsText(count: number): string | null {
  if (count === 0) {
    return null;
  }
  return `${String(count)} direct ${count === 1 ? "report" : "reports"}`;
}

/**
 * A line of the tree's card cut to `max` characters, with an ellipsis when it is cut. The tree
 * draws with SVG text, which cannot truncate by itself.
 */
export function fitLine(text: string, max: number): string {
  return text.length <= max ? text : `${text.slice(0, max - 1).trimEnd()}…`;
}
