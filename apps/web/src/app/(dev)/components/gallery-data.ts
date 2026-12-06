import type { CommentItem } from "@/components/shared/comments";
import type { OrgNode } from "@/components/shared/org-chart-types";
import type { Session } from "@/lib/session/session";

// Invented sample data for the component gallery; no real person, company or address.

export const gallerySession: Session = {
  user: {
    id: "u1",
    employeeId: "e1",
    displayName: "Mira Holt",
    email: "mira.holt@example.com",
    pictureUrl: null,
  },
  organization: {
    name: "Northwind Studio",
    logoUrl: null,
    timeZone: "America/New_York",
    currency: "USD",
    isDemo: false,
    demoEndsAt: null,
    demoPerson: null,
  },
  capabilities: {
    isAdmin: true,
    isManager: true,
    hasCompensationPermission: true,
    hasFeedbackRequests: true,
  },
};

export type GalleryDepartment = { id: string; name: string; head: string; people: number };

export const galleryDepartments: GalleryDepartment[] = [
  { id: "d1", name: "Operations", head: "Mira Holt", people: 12 },
  { id: "d2", name: "Finance", head: "Jonas Pike", people: 5 },
  { id: "d3", name: "Engineering", head: "Ana Lee", people: 23 },
];

export const galleryPeople = [
  { id: "e1", displayName: "Mira Holt", pictureUrl: null, secondary: "Head of operations" },
  { id: "e2", displayName: "Jonas Pike", pictureUrl: null, secondary: "Accountant" },
  { id: "e3", displayName: "Ana Lee", pictureUrl: null, secondary: "Engineering lead" },
];

export const galleryNames: Record<string, string> = Object.fromEntries(
  galleryPeople.map((person) => [person.id, person.displayName]),
);

export const galleryComments: CommentItem[] = [
  {
    id: "c1",
    parentId: null,
    createdAt: "2026-12-01T14:00:00Z",
    editedAt: null,
    author: galleryPeople[1] ?? { displayName: "", pictureUrl: null },
    body: "Welcome aboard, @[e3]!",
    can: { edit: false, delete: true },
    likes: { count: 3, liked: true },
  },
  {
    id: "c2",
    parentId: "c1",
    createdAt: "2026-12-01T15:30:00Z",
    editedAt: "2026-12-01T15:40:00Z",
    author: galleryPeople[2] ?? { displayName: "", pictureUrl: null },
    body: "Thank you! Glad to be here.",
    can: { edit: true, delete: true },
    likes: { count: 0, liked: false },
  },
];

const leaf = (id: string, index: number, department: string): OrgNode => ({
  id,
  person: galleryPeople[index] ?? { displayName: "", pictureUrl: null },
  department,
  directReports: 0,
  reports: [],
});

export const galleryOrg: OrgNode[] = [
  {
    ...leaf("e1", 0, "Operations"),
    directReports: 2,
    reports: [leaf("e2", 1, "Finance"), leaf("e3", 2, "Engineering")],
  },
];
