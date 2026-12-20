import { z } from "zod";

/** Compose passes an unset value as "", which means the same as leaving it out (CFG-03). */
const optional = <Schema extends z.ZodType>(schema: Schema) =>
  z.preprocess((value) => (value === "" ? undefined : value), schema.optional());

// The only reader of process.env in the web app (05-architecture.md WEB-42); validated at start.
const schema = z
  .object({
    API_INTERNAL_URL: z.url().default("http://api:8080"),
    DEMO_VISITS_URL: optional(
      z.url({ protocol: /^https?$/ }).transform((url) => new URL(url).origin),
    ),
    DEMO_VISITS_WEBSITE_ID: optional(z.uuid()),
  })
  .refine(
    (value) =>
      (value.DEMO_VISITS_URL === undefined) === (value.DEMO_VISITS_WEBSITE_ID === undefined),
    { message: "DEMO_VISITS_URL and DEMO_VISITS_WEBSITE_ID are set together or not at all" },
  );

export const env = schema.parse({
  API_INTERNAL_URL: process.env["API_INTERNAL_URL"],
  DEMO_VISITS_URL: process.env["DEMO_VISITS_URL"],
  DEMO_VISITS_WEBSITE_ID: process.env["DEMO_VISITS_WEBSITE_ID"],
});

/** Where the public demo pages report their visits; undefined, the default, means nowhere. */
export const demoVisits =
  env.DEMO_VISITS_URL !== undefined && env.DEMO_VISITS_WEBSITE_ID !== undefined
    ? { collector: env.DEMO_VISITS_URL, websiteId: env.DEMO_VISITS_WEBSITE_ID }
    : undefined;

/** Development adds `'unsafe-eval'` to the page CSP for the framework's tooling (SEC-64). */
export const isDevelopment = process.env.NODE_ENV === "development";

/** A production build: the component gallery is not served (05-architecture.md WEB-01). */
export const isProduction = process.env.NODE_ENV === "production";
