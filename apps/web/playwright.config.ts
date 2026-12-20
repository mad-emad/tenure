import { defineConfig, devices } from "@playwright/test";

// The end-to-end journeys (07-testing.md TEST-38): Chromium only, in two passes against a running
// stack. TENURE_E2E_PASS picks the pass: "demo" (the default, demo enabled) runs the demo journeys
// side by side; "self-hosted" (demo disabled, a fresh database) runs first-run setup and the
// emailed links in order. TENURE_E2E_BASE_URL is where the stack's web app answers; the
// self-hosted pass also reads the stack's setup code and Mailpit's address from the environment.
const selfHosted = process.env.TENURE_E2E_PASS === "self-hosted";

export default defineConfig({
  testDir: "./e2e",
  testMatch: selfHosted ? "self-hosted.spec.ts" : "demo-*.spec.ts",
  fullyParallel: !selfHosted,
  workers: selfHosted ? 1 : 4,
  retries: 1,
  timeout: 90_000,
  forbidOnly: true,
  reporter: "list",
  metadata: {
    setupCode: process.env.TENURE_E2E_SETUP_CODE ?? "",
    mailpit: process.env.TENURE_E2E_MAILPIT_URL ?? "http://localhost:8025",
  },
  use: {
    baseURL: process.env.TENURE_E2E_BASE_URL ?? "http://localhost:3000",
    trace: "on-first-retry",
    video: "off",
  },
  projects: [{ name: "chromium", use: { ...devices["Desktop Chrome"] } }],
});
