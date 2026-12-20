// Journey 5 (07-testing.md TEST-39): two visitors run two demos, and a record of one is not found
// in the other (ISO-09).
import { expect, test } from "@playwright/test";
import { startDemo, visit } from "./support";

test("a record of one demo is not found from another demo", async ({ browser }) => {
  const visitorA = await browser.newContext();
  const visitorB = await browser.newContext();
  try {
    const pageA = await visitorA.newPage();
    await startDemo(pageA, "Amara");
    await visit(pageA, "/leave");
    const request = pageA.getByRole("link", { name: /Annual leave · 2 days Waiting$/ });
    const path = await request.getAttribute("href");
    expect(path).toMatch(/^\/leave\/requests\//);

    const pageB = await visitorB.newPage();
    await startDemo(pageB, "Amara");
    await pageB.goto(path ?? "");
    // The API answers 404 for another organization's record, as for one that never existed.
    await expect(
      pageB.getByText("This item no longer exists or you no longer have access to it."),
    ).toBeVisible();
  } finally {
    await visitorA.close();
    await visitorB.close();
  }
});
