// oxlint-disable-next-line import/no-unassigned-import -- marks the module server-only, so a client import fails the build
import "server-only";
import type { Route } from "next";
import { headers } from "next/headers";
import { notFound, redirect } from "next/navigation";
import { homeFor, routes, signInWithNext } from "@/lib/routes";
import { type GuardedArea, mayOpenArea } from "@/lib/session/area-guards";
import { getInstance } from "@/lib/session/get-instance";
import { getSession, readSessionState } from "@/lib/session/get-session";
import { pathHeader } from "@/lib/session/cookie";
import type { Session } from "@/lib/session/session";

// The signed-in group's guard (WEB-02): no session leads to sign-in with `next`, or to setup
// while setup is open (HOST-51); an ended demo's session leads to "This demo has ended"
// (DEMO-26).
export async function requireSession(): Promise<Session> {
  const state = await readSessionState();
  if (state.kind === "signed-in") {
    return state.session;
  }
  if (state.kind === "demo-ended") {
    return redirect(routes.demoEnded);
  }
  const instance = await getInstance();
  if (instance.setupRequired) {
    return redirect(routes.setup);
  }
  const path = (await headers()).get(pathHeader) ?? routes.home;
  return redirect(signInWithNext(path));
}

// An area guard: "page not found" for a person outside the area's audience (PROD-10).
export async function requireArea(area: GuardedArea): Promise<Session> {
  const session = await requireSession();
  if (!mayOpenArea(session.capabilities, area)) {
    notFound();
  }
  return session;
}

// The auth pages' guard (WEB-11, HOST-51): while setup is open every auth page leads to setup.
export async function redirectWhileSetup(): Promise<void> {
  const instance = await getInstance();
  if (instance.setupRequired) {
    redirect(routes.setup);
  }
}

// Sign-in and forgot password send a signed-in person to their home (WEB-05).
export async function redirectSignedIn(): Promise<void> {
  const session = await getSession();
  if (session !== null) {
    redirect(homeFor(session));
  }
}

// When the browser holds a demo organization's session, reset and invitation links explain at
// once that passwords are not set in the demo, with "Back to the demo" to the person's home
// (WEB-07, SEC-41). Null otherwise.
export async function demoBackHref(): Promise<Route | null> {
  const session = await getSession();
  return session?.organization.isDemo === true ? homeFor(session) : null;
}
