import type { Capabilities } from "@/lib/session/session";

/** The guarded route groups of 05-architecture.md WEB-02. */
export type GuardedArea = "team" | "organization" | "compensation";

/** Whether a person may open a guarded area; the guard layouts call `notFound()` otherwise. */
const areaChecks: Record<GuardedArea, (capabilities: Capabilities) => boolean> = {
  team: (capabilities) => capabilities.isManager,
  organization: (capabilities) => capabilities.isAdmin,
  compensation: (capabilities) => capabilities.isAdmin && capabilities.hasCompensationPermission,
};

export function mayOpenArea(capabilities: Capabilities, area: GuardedArea): boolean {
  return areaChecks[area](capabilities);
}

/** The path prefix of each guarded area, for the navigation check of AUTHZ-26. */
export const areaPrefixes: Record<GuardedArea, string> = {
  team: "/team",
  organization: "/admin",
  compensation: "/admin/compensation",
};
