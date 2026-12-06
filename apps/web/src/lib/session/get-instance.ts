// oxlint-disable-next-line import/no-unassigned-import -- marks the module server-only, so a client import fails the build
import "server-only";
import { cache } from "react";
import type { Instance } from "@/lib/api/contract";
import { env } from "@/lib/env";

// The public instance facts (05-architecture.md WEB-21, 08-self-hosting.md HOST-50), read once
// per server request and never cached across requests.
export const getInstance = cache(async (): Promise<Instance> => {
  const response = await fetch(new URL("/api/v1/instance", env.API_INTERNAL_URL), {
    headers: { accept: "application/json" },
    cache: "no-store",
  });
  if (!response.ok) {
    throw new Error(`The instance could not be read (status ${String(response.status)}).`);
  }
  // oxlint-disable-next-line typescript/no-unsafe-type-assertion -- the body is the instance of API-76
  return (await response.json()) as Instance;
});
