// Journey 3 (07-testing.md TEST-39, decision D62): a demo issues invitation links to copy and
// refuses to set a password through them.
import { expect, test } from "@playwright/test";
import { addPerson, startDemo } from "./support";

test("an invitation in a demo is shown to copy and opens no password form", async ({ page }) => {
  await startDemo(page, "Lina");
  await addPerson(page, "Noor Hassan", "noor.hassan@example.com");

  const delivery = page.getByRole("dialog", { name: "Invitation link" });
  const link = await delivery.getByRole("textbox", { name: "Link for Noor Hassan" }).inputValue();
  expect(link).toMatch(/\/activate#token=/);

  const { pathname, hash } = new URL(link);
  await page.goto(pathname + hash);
  await expect(page.getByText("Passwords are not set in the demo.")).toBeVisible();
  await expect(page.getByLabel(/password/i)).toHaveCount(0);
});
