// Journey 8 (07-testing.md TEST-39): the employee home holds together right to left.
import { expect, test } from "@playwright/test";
import { expectFits, startDemo } from "./support";

test("the employee home right to left keeps its width and puts the sidebar on the right", async ({
  page,
}) => {
  await startDemo(page, "Amara");
  await page.evaluate(() => document.documentElement.setAttribute("dir", "rtl"));
  await expectFits(page);
  const sidebar = await page.getByRole("navigation", { name: "Navigation" }).boundingBox();
  const viewport = page.viewportSize();
  expect(sidebar).not.toBeNull();
  expect(viewport).not.toBeNull();
  // The sidebar's middle is in the right half of the window.
  expect((sidebar?.x ?? 0) + (sidebar?.width ?? 0) / 2).toBeGreaterThan((viewport?.width ?? 0) / 2);
});
