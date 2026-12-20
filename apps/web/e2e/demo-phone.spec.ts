// Journey 6 (07-testing.md TEST-39): the most-used flows at the phone width of UI-64.
import { expect, test } from "@playwright/test";
import { expectFits, startDemo, visit } from "./support";

test.use({ viewport: { width: 360, height: 800 } });

test("on a phone the contributor checks in and asks for a day of leave", async ({ page }) => {
  await startDemo(page, "Amara");
  await expectFits(page);
  await page.getByRole("button", { name: "Check in" }).click();
  await expect(page.getByText("Checked in", { exact: true })).toBeVisible();

  await visit(page, "/leave");
  await page.getByRole("button", { name: "Request leave" }).click();
  const form = page.getByRole("dialog", { name: "Request leave" });
  await form.getByRole("combobox", { name: "Leave policy (required)" }).click();
  await page.getByRole("option", { name: "Annual leave" }).click();
  // The second Tuesday shown for next month (the first can be an outside day of this month):
  // a working day clear of the seeded requests. The last date follows the first.
  await form.getByRole("button", { name: "First date (required)" }).click();
  await page.getByRole("button", { name: "Next month" }).click();
  await page
    .getByRole("button", { name: /^Tuesday, / })
    .nth(1)
    .click();
  await expect(form.getByRole("button", { name: "Last date (required)" })).toHaveText(
    await form.getByRole("button", { name: "First date (required)" }).innerText(),
  );
  // The first press shows the counted days to review; the second sends the request (LEAVE-44).
  await form.getByRole("button", { name: "Submit request" }).click();
  await expect(form.getByRole("alert")).toHaveText(
    "Review the counted days, then submit the request.",
  );
  await form.getByRole("button", { name: "Submit request" }).click();
  await expect(form).toBeHidden();

  // Submitting opens the new request, waiting for a decision.
  await expect(page.getByRole("heading", { name: "Annual leave", level: 1 })).toBeVisible();
  await expect(page.getByRole("definition").filter({ hasText: /^Waiting$/ })).toBeVisible();
  await expect(page.getByRole("definition").filter({ hasText: /^1 day$/ })).toBeVisible();
  await expectFits(page);
});
