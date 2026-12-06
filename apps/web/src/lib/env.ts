import { z } from "zod";

// The only reader of process.env in the web app (05-architecture.md WEB-42); validated at start.
const schema = z.object({
  API_INTERNAL_URL: z.url().default("http://api:8080"),
});

export const env = schema.parse({
  API_INTERNAL_URL: process.env["API_INTERNAL_URL"],
});
