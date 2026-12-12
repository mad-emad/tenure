import { describe, expect, it } from "vitest";
import { forgetStartKey, requestStart, startKey, takeStartRequest } from "./demo-storage";

function memoryStore() {
  const values = new Map<string, string>();
  return {
    getItem: (name: string) => values.get(name) ?? null,
    setItem: (name: string, value: string) => void values.set(name, value),
    removeItem: (name: string) => void values.delete(name),
  };
}

describe("the start flag", () => {
  it("is read once", () => {
    const store = memoryStore();
    requestStart("startOver", store);
    expect(takeStartRequest(store)).toBe("startOver");
    expect(takeStartRequest(store)).toBeNull();
  });

  it("is absent on a cold visit", () => {
    expect(takeStartRequest(memoryStore())).toBeNull();
  });
});

describe("the start key", () => {
  it("stays the same until it is forgotten", () => {
    const store = memoryStore();
    let made = 0;
    const create = () => `key-${++made}`;
    expect(startKey(store, create)).toBe("key-1");
    expect(startKey(store, create)).toBe("key-1");
    forgetStartKey(store);
    expect(startKey(store, create)).toBe("key-2");
  });
});
