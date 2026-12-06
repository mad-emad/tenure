import { z } from "zod";

// The only reader of process.env in the web app (05-architecture.md WEB-42); validated at start.
const schema = z.object({
  API_INTERNAL_URL: z.url().default("http://api:8080"),
});

export const env = schema.parse({
  API_INTERNAL_URL: process.env["API_INTERNAL_URL"],
});

/** Development adds `'unsafe-eval'` to the page CSP for the framework's tooling (SEC-64). */
export const isDevelopment = process.env.NODE_ENV === "development";
