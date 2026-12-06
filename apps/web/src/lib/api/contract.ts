import { getSession } from "@/lib/api/generated/identity/identity";
import type { getInstance } from "@/lib/api/generated/setup/setup";

/** The session read for `lib/session`, which may not import the generated client itself. */
export const readSession = getSession;

// Response types the hand-written parts of lib/ need, named from the generated operations so
// that a schema rename in the contract does not break them (only lib/api may import the
// generated client, 06-tooling.md TOOL-12).
export type Instance = Awaited<ReturnType<typeof getInstance>>;
export type SessionResponse = Awaited<ReturnType<typeof getSession>>;
