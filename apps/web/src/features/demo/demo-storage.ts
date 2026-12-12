// What a tab remembers between the demo pages (09-demo.md §2.1): the one-time flag a user's click
// leaves for `/demo`, and the idempotency key of the start in progress. Neither is a private
// record; both live in `sessionStorage`, so they stay with the tab and end with it.

const flagName = "tenure.demo.start";
const keyName = "tenure.demo.key";

/** What the click asked `/demo` to do: a new demo, or a fresh one in place of the current one. */
export type StartRequest = "start" | "startOver";

type Store = Pick<Storage, "getItem" | "setItem" | "removeItem">;

/** Leaves the one-time flag for `/demo` (step 1 of §2.1, DEMO-01). */
export function requestStart(kind: StartRequest, store: Store = sessionStorage): void {
  store.setItem(flagName, kind);
}

/** Reads and removes the flag, so a reload or a crawler never starts a demo (DEMO-01). */
export function takeStartRequest(store: Store = sessionStorage): StartRequest | null {
  const value = store.getItem(flagName);
  store.removeItem(flagName);
  return value === "start" || value === "startOver" ? value : null;
}

/** The key of this tab's start: created once and kept until a demo is ready (step 3, DEMO-03). */
export function startKey(
  store: Store = sessionStorage,
  create: () => string = () => crypto.randomUUID(),
): string {
  const kept = store.getItem(keyName);
  if (kept !== null && kept !== "") {
    return kept;
  }
  const key = create();
  store.setItem(keyName, key);
  return key;
}

/** Forgets the key once a demo is ready or its organization has ended. */
export function forgetStartKey(store: Store = sessionStorage): void {
  store.removeItem(keyName);
}
