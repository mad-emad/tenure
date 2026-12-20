// Journey 1 (07-testing.md TEST-39): the demo story with all three people.
import { expect, test } from "@playwright/test";
import { expectFits, startDemo, switchTo, visit } from "./support";

test("a leave request and an expense go through the demo's three people", async ({ page }) => {
  await startDemo(page, "Amara");
  await expectFits(page);

  await visit(page, "/leave");
  // The innermost element holding the policy's heading and its figures is its card.
  const annual = page
    .locator("*")
    .filter({ has: page.getByRole("heading", { name: "Annual leave", level: 3 }) })
    .filter({ hasText: "Booked" })
    .last();
  await expect(annual.getByRole("definition")).toHaveText(["0.5 days", "0 days", "2 days"]);
  const request = page.getByRole("link", { name: /Annual leave · 2 days Waiting$/ });
  await expect(request).toBeVisible();
  const requestUrl = await request.getAttribute("href");

  await switchTo(page, "Mateo");
  await visit(page, "/team/approvals");
  await page.getByRole("link", { name: "Annual leave Leave request" }).click();
  await expectFits(page);
  await page.getByRole("button", { name: "Approve", exact: true }).click();
  await page
    .getByRole("dialog", { name: "Approve leave request?" })
    .getByRole("button", { name: "Approve request" })
    .click();
  await expect(page.getByRole("definition").filter({ hasText: /^Approved$/ })).toBeVisible();

  await switchTo(page, "Amara");
  await visit(page, "/leave");
  await expect(page.locator(`a[href="${requestUrl}"]`)).toContainText("Approved");
  // Taken, booked and waiting: the two waiting days are now booked (LEAVE-34).
  await expect(annual.getByRole("definition")).toHaveText(["0.5 days", "2 days", "0 days"]);

  await switchTo(page, "Mateo");
  await visit(page, "/expenses");
  await page.getByRole("link", { name: "Platform engineering conference" }).click();
  await page.waitForURL(/\/expenses\/[0-9a-f-]{36}$/);
  const expensePath = new URL(page.url()).pathname;
  await expect(page.getByRole("definition").filter({ hasText: /^Waiting$/ })).toBeVisible();

  await switchTo(page, "Lina");
  await visit(page, expensePath);
  await page.getByRole("button", { name: "Approve", exact: true }).click();
  await page
    .getByRole("dialog", { name: "Approve expense request?" })
    .getByRole("button", { name: /^Approve/ })
    .click();
  await page.getByRole("button", { name: "Mark paid" }).click();
  await page
    .getByRole("dialog", { name: "Mark this expense request paid?" })
    .getByRole("button", { name: "Mark paid" })
    .click();
  await expect(page.getByRole("definition").filter({ hasText: /^Paid$/ })).toBeVisible();

  await switchTo(page, "Mateo");
  await visit(page, expensePath);
  await expect(page.getByRole("definition").filter({ hasText: /^Paid$/ })).toBeVisible();
});
