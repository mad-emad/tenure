import type { Route } from "next";
import type { OrgNode } from "@/components/shared/org-chart-types";
import type { GetOrgChartNode } from "@/lib/api/generated/model";

// The API sends every shown person once, with the manager it found among them (ORG-36 to
// ORG-38); this nests them. A node whose manager is not in the list is a root, and the order of
// the list (by name) is kept at every level.
export function buildOrgTree(nodes: GetOrgChartNode[], hrefFor?: (id: string) => Route): OrgNode[] {
  const byId = new Map<string, OrgNode>();
  for (const node of nodes) {
    byId.set(node.id, {
      id: node.id,
      person: { displayName: node.name, pictureUrl: node.pictureUrl, secondary: node.jobTitle },
      department: node.department,
      href: hrefFor?.(node.id),
      directReports: node.directReports,
      reports: [],
    });
  }
  const roots: OrgNode[] = [];
  for (const node of nodes) {
    const built = byId.get(node.id);
    const manager = node.managerId === null ? undefined : byId.get(node.managerId);
    if (built === undefined) {
      continue;
    }
    if (manager === undefined) {
      roots.push(built);
    } else {
      manager.reports.push(built);
    }
  }
  return roots;
}
