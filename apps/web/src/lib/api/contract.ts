import type { getInstance } from "@/lib/api/generated/setup/setup";

// Response types the hand-written parts of lib/ need, named from the generated operations so
// that a schema rename in the contract does not break them (only lib/api may import the
// generated client, 06-tooling.md TOOL-12).
export type Instance = Awaited<ReturnType<typeof getInstance>>;
