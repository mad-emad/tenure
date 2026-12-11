import { it, expect } from "vitest";
import { announcementSchema } from "./schemas";
const post = {
  title: " Team update ",
  body: "Welcome",
  audienceScope: "everyone",
  audienceIds: [],
};
it("trims a public post and refuses blank or oversized content", () => {
  expect(announcementSchema.parse(post).title).toBe("Team update");
  for (const body of ["  ", "x".repeat(5001)])
    expect(announcementSchema.safeParse({ ...post, body }).success).toBe(false);
});
it.each(["company", "department", "employees"])("requires a selection for %s", (audienceScope) => {
  expect(announcementSchema.safeParse({ ...post, audienceScope }).success).toBe(false);
  expect(
    announcementSchema.safeParse({ ...post, audienceScope, audienceIds: ["id"] }).success,
  ).toBe(true);
});
it("refuses stale selections on a public post", () =>
  expect(announcementSchema.safeParse({ ...post, audienceIds: ["id"] }).success).toBe(false));
