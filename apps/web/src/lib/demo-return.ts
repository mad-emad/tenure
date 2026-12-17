import { z } from "zod";

// What a browser keeps so that a visitor who signed out of the demo can sign back in to it
// (09-demo.md DEMO-03): the key their demo was started with, which the API answers again with a
// session for the same workspace, until when, and, once they sign out, who they were. It holds
// no password, because no demo person has one (SEED-11), and it ends with the workspace.

const recordName = "tenure.demo.return";

// The three demo people of 09-demo.md DEMO-28, by the keys the API switches on.
const personKey = z.enum(["hrAdmin", "teamLead", "contributor"]);
export type DemoReturnPerson = z.infer<typeof personKey>;

const recordShape = z.object({
  key: z.string().min(1),
  expiresAt: z.string().min(1),
  // Who signed out; null until someone has. A value this build does not know reads as null.
  person: personKey.nullable().catch(null),
  email: z.string().min(1).nullable().catch(null),
});

export type DemoReturn = z.infer<typeof recordShape>;

type Store = Pick<Storage, "getItem" | "setItem" | "removeItem">;

/** The browser's store, or none where it is switched off; then the demo is simply not kept. */
function browserStore(): Store | null {
  try {
    return typeof localStorage === "undefined" ? null : localStorage;
  } catch {
    return null;
  }
}

function write(record: DemoReturn, store: Store | null): void {
  try {
    store?.setItem(recordName, JSON.stringify(record));
  } catch {
    // A full or blocked store: the visitor signs in the ordinary way.
  }
}

/** The raw record, as it was written. */
export function rawDemoReturn(store: Store | null = browserStore()): string | null {
  try {
    return store?.getItem(recordName) ?? null;
  } catch {
    return null;
  }
}

/**
 * The record a raw value holds; a damaged or foreign one reads as none. With `now`, a record
 * whose workspace has ended reads as none too.
 */
export function parseDemoReturn(raw: string | null, now?: Date): DemoReturn | null {
  if (raw === null) {
    return null;
  }
  let value: unknown;
  try {
    value = JSON.parse(raw);
  } catch {
    return null;
  }
  const record = recordShape.safeParse(value);
  if (!record.success) {
    return null;
  }
  if (now !== undefined && !(new Date(record.data.expiresAt) > now)) {
    return null;
  }
  return record.data;
}

/** The raw record while its workspace is still alive: a stable value for a store subscription. */
export function liveDemoReturn(
  now: Date = new Date(),
  store: Store | null = browserStore(),
): string | null {
  const raw = rawDemoReturn(store);
  return parseDemoReturn(raw, now) === null ? null : raw;
}

/** Keeps the key of a demo that has just become ready (or was started over). */
export function keepDemoReturn(
  key: string,
  expiresAt: string,
  store: Store | null = browserStore(),
): void {
  write({ key, expiresAt, person: null, email: null }, store);
}

/** Notes who signed out, so the sign-in page can show them and bring them back as themselves. */
export function noteDemoSignOut(
  person: DemoReturnPerson | null,
  email: string,
  now: Date = new Date(),
  store: Store | null = browserStore(),
): void {
  const kept = parseDemoReturn(rawDemoReturn(store), now);
  if (kept !== null) {
    write({ ...kept, person, email }, store);
  }
}

export function forgetDemoReturn(store: Store | null = browserStore()): void {
  try {
    store?.removeItem(recordName);
  } catch {
    // Nothing was kept.
  }
}
