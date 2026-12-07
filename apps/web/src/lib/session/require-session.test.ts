import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

// 09-demo.md DEMO-26, 04-security.md SEC-42: a signed-in page opened with an ended demo's
// session leads to "This demo has ended"; any other 401 leads to sign-in with `next`.

vi.mock("server-only", () => ({}));
vi.mock("next/headers", () => ({
  headers: () =>
    Promise.resolve(new Headers({ cookie: "tenure_session=abc", "x-tenure-path": "/leave" })),
}));
vi.mock("next/navigation", () => ({
  notFound: () => {
    throw new Error("NEXT_NOT_FOUND");
  },
  redirect: (to: string) => {
    throw new Error(`NEXT_REDIRECT ${to}`);
  },
}));
vi.mock("./get-instance", () => ({
  getInstance: () =>
    Promise.resolve({ setupRequired: false, demoEnabled: true, demoLifetimeHours: 24 }),
}));

const { requireSession } = await import("./require-session");

function answer(status: number, body: string): void {
  vi.stubGlobal(
    "fetch",
    vi.fn(() =>
      Promise.resolve(
        new Response(body, { status, headers: { "content-type": "application/problem+json" } }),
      ),
    ),
  );
}

describe("requireSession", () => {
  beforeEach(() => {
    vi.unstubAllGlobals();
  });
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it("sends an ended demo's session to the demo-ended page", async () => {
    answer(401, JSON.stringify({ status: 401, code: "demo.expired", title: "The demo ended." }));
    await expect(requireSession()).rejects.toThrow("NEXT_REDIRECT /demo/ended");
  });

  it("sends any other refused session to sign in with next", async () => {
    answer(401, JSON.stringify({ status: 401, code: "common.unauthenticated" }));
    await expect(requireSession()).rejects.toThrow("NEXT_REDIRECT /sign-in?next=%2Fleave");
  });

  it("treats a 401 without a JSON body as signed out", async () => {
    answer(401, "Unauthorized");
    await expect(requireSession()).rejects.toThrow("NEXT_REDIRECT /sign-in?next=%2Fleave");
  });
});
