// Journey 2 (07-testing.md TEST-39): checking in and out through the real server clock.
import { expect, test } from "@playwright/test";
import { startDemo, visit } from "./support";

test("the contributor checks in and out and the day shows the session", async ({ page }) => {
  await startDemo(page, "Amara");
  await visit(page, "/attendance");
  await page.getByRole("button", { name: "Check in" }).click();
  await expect(page.getByText("Checked in", { exact: true })).toBeVisible();
  await page.getByRole("button", { name: "Check out" }).click();
  await expect(page.getByText("Checked out", { exact: true })).toBeVisible();

  // One finished session today, with both times and the minutes worked.
  const sessions = page.getByRole("list", { name: "Today's sessions" }).getByRole("listitem");
  await expect(sessions).toHaveCount(1);
  await expect(sessions.first().locator("time")).toHaveCount(2);
  await expect(sessions.first()).toContainText(/\d+ min/);
  await expect(page.getByText(/^\d+ (h|min).* worked today/)).toBeVisible();
});
