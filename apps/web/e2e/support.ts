// Shared steps of the end-to-end journeys (07-testing.md TEST-38 to TEST-40). Elements are found
// by role and accessible name, so the journeys also prove that the controls are named.
import { type Page, expect } from "@playwright/test";

export type DemoPerson = "Lina" | "Mateo" | "Amara";

/** Starts a demo from the landing page and enters it as `person` (09-demo.md §2.1). */
export async function startDemo(page: Page, person: DemoPerson) {
  await page.goto("/");
  await page.getByRole("button", { name: "Try demo" }).first().click();
  await expect(page.getByRole("heading", { name: "Setting up your workspace" })).toBeVisible();
  const ready = page.getByRole("form", { name: "Your workspace is ready to use" });
  await expect(ready).toBeVisible({ timeout: 60_000 });
  // The radio itself is visually hidden; its label is what a person presses.
  await ready.getByText(new RegExp(`^${person} `)).click();
  await ready.getByRole("button", { name: `Enter as ${person}` }).click();
  await page.waitForURL(homeOf(person));
}

/** Where each demo person lands (DEMO-29, PROD-37). */
const homeOf = (person: DemoPerson) => (person === "Lina" ? /\/admin\/dashboard$/ : /\/home$/);

/** Becomes another demo person through the demo bar (DEMO-26). */
export async function switchTo(page: Page, person: DemoPerson) {
  const demoControls = page.getByRole("region", { name: "Demo controls" });
  await demoControls.getByRole("button", { name: /^Viewing as / }).click();
  await page.getByRole("menuitem", { name: new RegExp(`^${person} `) }).click();
  await page.waitForURL(homeOf(person));
  await expect(
    demoControls.getByRole("button", { name: new RegExp(`^Viewing as ${person} `) }),
  ).toBeVisible();
}

/** Opens a page by its path and checks it is no wider than the viewport (UI-64). */
export async function visit(page: Page, path: string) {
  await page.goto(path);
  await expectFits(page);
}

export async function expectFits(page: Page) {
  await page.waitForLoadState("networkidle");
  const overflow = await page.evaluate(
    () => document.documentElement.scrollWidth - document.documentElement.clientWidth,
  );
  expect(overflow, `${page.url()} is wider than the viewport`).toBeLessThanOrEqual(0);
}

/** Adds a person from the Admin's form, starting today on the first company and shift (PPL-20). */
export async function addPerson(page: Page, name: string, email: string) {
  await visit(page, "/admin/employees/new");
  await page.getByRole("textbox", { name: "Full name (required)" }).fill(name);
  await page.getByRole("textbox", { name: "Work email (required)" }).fill(email);
  await page.getByRole("combobox", { name: "Company (required)" }).click();
  await page.getByRole("option").first().click();
  await page.getByRole("button", { name: "Joining date (required)" }).click();
  await page.getByRole("button", { name: /^Today, / }).click();
  await page.getByRole("combobox", { name: "Shift (required)" }).click();
  await page.getByRole("option").first().click();
  await page.getByRole("button", { name: "Add person" }).click();
}
