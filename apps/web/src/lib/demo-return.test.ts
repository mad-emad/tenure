import { describe, expect, it } from "vitest";
import {
  forgetDemoReturn,
  keepDemoReturn,
  liveDemoReturn,
  noteDemoSignOut,
  parseDemoReturn,
  rawDemoReturn,
} from "./demo-return";

function memoryStore() {
  const values = new Map<string, string>();
  return {
    getItem: (name: string) => values.get(name) ?? null,
    setItem: (name: string, value: string) => void values.set(name, value),
    removeItem: (name: string) => void values.delete(name),
  };
}

const now = new Date("2026-12-17T10:00:00Z");
const later = "2026-12-17T14:00:00Z";

// 09-demo.md DEMO-03: the start key answers again with a session for the same workspace, so a
// visitor who signed out can come back while the workspace lives.
describe("the demo return record", () => {
  it("keeps the key of a ready demo and, after a sign-out, who signed out", () => {
    const store = memoryStore();
    keepDemoReturn("key-1", later, store);
    expect(parseDemoReturn(rawDemoReturn(store), now)).toEqual({
      key: "key-1",
      expiresAt: later,
      person: null,
      email: null,
    });
    noteDemoSignOut("teamLead", "lead@example.com", now, store);
    expect(parseDemoReturn(rawDemoReturn(store), now)).toEqual({
      key: "key-1",
      expiresAt: later,
      person: "teamLead",
      email: "lead@example.com",
    });
  });

  it("reads as none once the workspace has ended", () => {
    const store = memoryStore();
    keepDemoReturn("key-1", later, store);
    expect(liveDemoReturn(now, store)).toBe(rawDemoReturn(store));
    expect(parseDemoReturn(rawDemoReturn(store), new Date(later))).toBeNull();
    expect(liveDemoReturn(new Date(later), store)).toBeNull();
  });

  it("notes no sign-out without a kept demo, and forgets on request", () => {
    const store = memoryStore();
    noteDemoSignOut("hrAdmin", "admin@example.com", now, store);
    expect(rawDemoReturn(store)).toBeNull();
    keepDemoReturn("key-1", later, store);
    forgetDemoReturn(store);
    expect(rawDemoReturn(store)).toBeNull();
  });

  it("reads a damaged or foreign record as none", () => {
    expect(parseDemoReturn("not json", now)).toBeNull();
    expect(parseDemoReturn(JSON.stringify({ key: "", expiresAt: later }), now)).toBeNull();
    expect(
      parseDemoReturn(JSON.stringify({ key: "k", expiresAt: later, person: "owner" }), now),
    ).toEqual({ key: "k", expiresAt: later, person: null, email: null });
  });
});
