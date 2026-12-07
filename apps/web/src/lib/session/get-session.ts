// oxlint-disable-next-line import/no-unassigned-import -- marks the module server-only, so a client import fails the build
import "server-only";
import { headers } from "next/headers";
import { cache } from "react";
import { env } from "@/lib/env";
import type { Session } from "@/lib/session/session";

/**
 * What the session read found: a session, none, or the session of a demo organization that has
 * ended (`401 demo.expired`, 09-demo.md DEMO-26), which leads to "This demo has ended".
 */
export type SessionState =
  | { kind: "signed-in"; session: Session }
  | { kind: "signed-out" }
  | { kind: "demo-ended" };

// One session read per server request, shared by layouts and pages (05-architecture.md WEB-21,
// 10-interface.md PERF-01). It forwards the browser's Cookie header and never caches.
export const readSessionState = cache(async (): Promise<SessionState> => {
  const cookie = (await headers()).get("cookie");
  if (cookie === null || cookie === "") {
    return { kind: "signed-out" };
  }
  const response = await fetch(new URL("/api/v1/session", env.API_INTERNAL_URL), {
    headers: { cookie, accept: "application/json" },
    cache: "no-store",
  });
  if (response.status === 401) {
    return (await problemCode(response)) === "demo.expired"
      ? { kind: "demo-ended" }
      : { kind: "signed-out" };
  }
  if (!response.ok) {
    throw new Error(`The session could not be read (status ${String(response.status)}).`);
  }
  // oxlint-disable-next-line typescript/no-unsafe-type-assertion -- the body is the session of API-75
  return { kind: "signed-in", session: (await response.json()) as Session };
});

/** The session, or null on 401 (WEB-21). */
export const getSession = cache(async (): Promise<Session | null> => {
  const state = await readSessionState();
  return state.kind === "signed-in" ? state.session : null;
});

// The ProblemDetails code of a refusal; a body that is not JSON has none.
async function problemCode(response: Response): Promise<string | undefined> {
  try {
    const body: unknown = await response.json();
    if (typeof body === "object" && body !== null && "code" in body) {
      return typeof body.code === "string" ? body.code : undefined;
    }
  } catch {
    // Not JSON: an ordinary 401.
  }
  return undefined;
}
