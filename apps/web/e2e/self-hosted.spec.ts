// Journeys 4 and 9 (07-testing.md TEST-39), the demo-off pass: first-run setup, a password reset
// and an invitation, with the emails read from Mailpit. They run in order on a fresh database.
import { type APIRequestContext, type Page, expect, test } from "@playwright/test";
import { z } from "zod";
import { addPerson, expectFits, visit } from "./support";

test.describe.configure({ mode: "serial" });

// From playwright.config.ts, which reads the environment.
const settings = () =>
  z.object({ setupCode: z.string(), mailpit: z.string() }).parse(test.info().config.metadata);
const searchResult = z.object({
  messages: z.array(z.object({ ID: z.string(), Created: z.string() })),
});
const mail = z.object({ Text: z.string() });
const admin = { name: "Rana Saleh", email: "rana.saleh@example.com" };
// Fresh for each run, so no password is written in the repository.
const password = `first-${crypto.randomUUID()}`;
const newPassword = `reset-${crypto.randomUUID()}`;

/** The link to this site in the first email to `to` sent after `since`, read through Mailpit. */
async function linkMailedTo(request: APIRequestContext, to: string, baseURL: string, since: Date) {
  let link: string | undefined;
  await expect
    .poll(async () => {
      const { mailpit } = settings();
      const search = await request.get(`${mailpit}/api/v1/search`, {
        params: { query: `to:"${to}"` },
      });
      const { messages } = searchResult.parse(await search.json());
      const sent = messages.find((message) => new Date(message.Created) >= since);
      if (sent === undefined) return false;
      const message = await request.get(`${mailpit}/api/v1/message/${sent.ID}`);
      const { Text } = mail.parse(await message.json());
      link = Text.match(new RegExp(`${baseURL}/\\S+`))?.[0];
      return link !== undefined;
    })
    .toBe(true);
  return (link ?? "").slice(baseURL.length);
}

async function signIn(page: Page, email: string, secret: string) {
  await page.waitForLoadState("networkidle");
  await page.getByRole("textbox", { name: /^Email/ }).fill(email);
  await page.getByRole("textbox", { name: /^Password/ }).fill(secret);
  await page.getByRole("button", { name: "Sign in" }).click();
}

test("first-run setup creates the organization, and a reset link sets a new password", async ({
  page,
  request,
  baseURL,
}) => {
  const { setupCode } = settings();
  test.skip(setupCode === "", "TENURE_E2E_SETUP_CODE names the stack's setup code");
  await page.goto("/");
  await page.waitForURL(/\/setup$/);
  await page.getByRole("textbox", { name: "Setup code" }).fill(setupCode);
  await page.getByRole("button", { name: "Continue" }).click();

  await page.getByRole("textbox", { name: "Organization name (required)" }).fill("Cedar & Co");
  await page.getByRole("button", { name: "Time zone (required)" }).click();
  await page.getByRole("option", { name: /Cairo/ }).first().click();
  await page
    .getByRole("textbox", { name: "First company (legal name) (required)" })
    .fill("Cedar & Co LLC");
  await page.getByRole("textbox", { name: "Your full name (required)" }).fill(admin.name);
  await page.getByRole("textbox", { name: "Your work email (required)" }).fill(admin.email);
  await page.getByRole("textbox", { name: "Password (required)", exact: true }).fill(password);
  await page.getByRole("textbox", { name: "Confirm password (required)" }).fill(password);
  await page.getByRole("button", { name: "Create organization" }).click();
  await page.waitForURL(/\/admin\/dashboard$/);
  await expectFits(page);

  await page.getByRole("button", { name: new RegExp(`^${admin.name} `) }).click();
  await page.getByRole("menuitem", { name: "Sign out" }).click();
  await page
    .getByRole("dialog", { name: "Sign out?" })
    .getByRole("button", { name: "Sign out" })
    .click();
  await page.waitForURL(/\/sign-in/);

  await page.getByRole("link", { name: "Forgot password?" }).click();
  await page.waitForURL(/\/forgot-password$/);
  await page.waitForLoadState("networkidle");
  await page.getByRole("textbox", { name: /^Email/ }).fill(admin.email);
  const asked = new Date();
  await page.getByRole("button", { name: "Send reset link" }).click();
  await visit(page, await linkMailedTo(request, admin.email, baseURL ?? "", asked));
  await page.getByRole("textbox", { name: "New password (required)" }).fill(newPassword);
  await page.getByRole("textbox", { name: "Confirm password (required)" }).fill(newPassword);
  await page.getByRole("button", { name: "Set password" }).click();

  await page.waitForURL(/\/sign-in/);
  await signIn(page, admin.email, newPassword);
  await page.waitForURL(/\/admin\/dashboard$/);
});

test("an invitation emailed to a new person lets them set a password and sign in", async ({
  page,
  request,
  baseURL,
}) => {
  test.skip(settings().setupCode === "", "TENURE_E2E_SETUP_CODE names the stack's setup code");
  const person = { name: "Omar Nassar", email: "omar.nassar@example.com" };
  await visit(page, "/sign-in");
  await signIn(page, admin.email, newPassword);
  await page.waitForURL(/\/admin\/dashboard$/);

  const invited = new Date();
  await addPerson(page, person.name, person.email);
  // With email configured the link is mailed, never shown (PPL-22): the person's page opens.
  await page.waitForURL(/\/people\/[0-9a-f-]{36}/);
  const activation = await linkMailedTo(request, person.email, baseURL ?? "", invited);

  await page.context().clearCookies();
  await visit(page, activation);
  // The page greets the person and names the organization (decision D70).
  await expect(page.getByText(person.name)).toBeVisible();
  await expect(page.getByText("Cedar & Co")).toBeVisible();
  await page.getByRole("textbox", { name: "New password (required)" }).fill(password);
  await page.getByRole("textbox", { name: "Confirm password (required)" }).fill(password);
  await page.getByRole("button", { name: "Activate account" }).click();

  // Completing the link does not sign in (SEC-24).
  await page.waitForURL(/\/sign-in/);
  await signIn(page, person.email, password);
  await page.waitForURL(/\/home$/);
  await expectFits(page);
});
