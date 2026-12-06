import { defineConfig } from "vitest/config";

// Node environment by default; a test that needs a DOM opts in on its first line (07-testing.md TEST-34).
export default defineConfig({
  resolve: { tsconfigPaths: true },
  test: {
    environment: "node",
    include: ["src/**/*.test.{ts,tsx}", "tools/**/*.test.ts"],
    testTimeout: 60_000,
  },
});
