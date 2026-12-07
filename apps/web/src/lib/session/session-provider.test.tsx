// @vitest-environment happy-dom
import { QueryClientProvider } from "@tanstack/react-query";
import { cleanup, render, waitFor } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import type { ApiError as ApiErrorType } from "@/lib/api/problem";
import type { Session } from "./session";

// 04-security.md SEC-14: when a tab regains focus the session is read again; a `401` clears the
// whole client cache and leaves for "This demo has ended" (`demo.expired`) or for sign-in.

const readSession = vi.fn<() => Promise<Session>>();
vi.mock("@/lib/api/contract", () => ({ readSession: () => readSession() }));

const session: Session = {
  user: {
    id: "u1",
    employeeId: "e1",
    displayName: "Maya Lindqvist",
    email: "maya@example.com",
    pictureUrl: null,
  },
  organization: {
    name: "Northwind Studio",
    logoUrl: null,
    timeZone: "UTC",
    currency: "USD",
    isDemo: true,
    demoEndsAt: null,
    demoPerson: null,
  },
  capabilities: {
    isAdmin: false,
    isManager: false,
    hasCompensationPermission: false,
    hasFeedbackRequests: false,
  },
};

let assign: ReturnType<typeof vi.fn<(url: string | URL) => void>>;

// A fresh module graph per test, because the query client leaves the page only once per tab;
// the refusal is built from that graph's ApiError.
// The problem body ApiError carries; a test gives only the members it needs.
type Refusal = ConstructorParameters<typeof ApiErrorType>[1] & { status: number };

async function renderAndRefocus(refusal: Refusal | Error) {
  vi.resetModules();
  const { ApiError } = await import("@/lib/api/problem");
  readSession.mockRejectedValue(
    refusal instanceof Error ? refusal : new ApiError(refusal.status, refusal),
  );
  const { createQueryClient } = await import("@/lib/api/query-client");
  const { SessionProvider } = await import("./session-provider");
  const client = createQueryClient();
  client.setQueryData(["/api/v1/me"], { name: "Maya Lindqvist" });
  render(
    <QueryClientProvider client={client}>
      <SessionProvider session={session}>
        <p>Signed in</p>
      </SessionProvider>
    </QueryClientProvider>,
  );
  window.dispatchEvent(new Event("focus"));
  return client;
}

describe("SessionProvider's re-check on focus", () => {
  beforeEach(() => {
    assign = vi.fn<(url: string | URL) => void>();
    vi.spyOn(window.location, "assign").mockImplementation(assign);
    window.history.replaceState(null, "", "/leave?tab=mine");
  });
  afterEach(() => {
    cleanup();
    vi.restoreAllMocks();
    readSession.mockReset();
  });

  it("clears the cache and leaves for the demo-ended page on demo.expired", async () => {
    const client = await renderAndRefocus({ status: 401, code: "demo.expired" });
    await waitFor(() => {
      expect(assign).toHaveBeenCalledWith("/demo/ended");
    });
    expect(client.getQueryCache().getAll()).toEqual([]);
  });

  it("clears the cache and leaves for sign-in with next on any other 401", async () => {
    const client = await renderAndRefocus({ status: 401, code: "common.unauthenticated" });
    await waitFor(() => {
      expect(assign).toHaveBeenCalledWith("/sign-in?next=%2Fleave%3Ftab%3Dmine");
    });
    expect(client.getQueryCache().getAll()).toEqual([]);
  });

  it("keeps the page on an error that is not a 401", async () => {
    const client = await renderAndRefocus(new TypeError("Failed to fetch"));
    await waitFor(() => {
      expect(readSession).toHaveBeenCalled();
    });
    expect(assign).not.toHaveBeenCalled();
    expect(client.getQueryCache().getAll()).toHaveLength(1);
  });
});
