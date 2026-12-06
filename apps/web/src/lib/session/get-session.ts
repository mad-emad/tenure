// oxlint-disable-next-line import/no-unassigned-import -- marks the module server-only, so a client import fails the build
import "server-only";
import { headers } from "next/headers";
import { cache } from "react";
import { env } from "@/lib/env";
import type { Session } from "@/lib/session/session";

// One session read per server request, shared by layouts and pages (05-architecture.md WEB-21,
// 10-interface.md PERF-01). It forwards the browser's Cookie header and never caches.
export const getSession = cache(async (): Promise<Session | null> => {
  const cookie = (await headers()).get("cookie");
  if (cookie === null || cookie === "") {
    return null;
  }
  const response = await fetch(new URL("/api/v1/session", env.API_INTERNAL_URL), {
    headers: { cookie, accept: "application/json" },
    cache: "no-store",
  });
  if (response.status === 401) {
    return null;
  }
  if (!response.ok) {
    throw new Error(`The session could not be read (status ${String(response.status)}).`);
  }
  // oxlint-disable-next-line typescript/no-unsafe-type-assertion -- the body is the session of API-75
  return (await response.json()) as Session;
});
