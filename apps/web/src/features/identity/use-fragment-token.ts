"use client";

import { useSyncExternalStore } from "react";

let captured: string | null | undefined;

// Reads `#token=…` once, then removes the fragment from the address bar so the token is not left
// in history or shown on screen (05-architecture.md WEB-07, 04-security.md SEC-22).
function readToken(): string | null {
  if (captured !== undefined) {
    return captured;
  }
  const params = new URLSearchParams(window.location.hash.replace(/^#/, ""));
  const token = params.get("token");
  captured = token === null || token.trim() === "" ? null : token.trim();
  if (window.location.hash !== "") {
    window.history.replaceState(
      window.history.state,
      "",
      window.location.pathname + window.location.search,
    );
  }
  return captured;
}

const subscribe = () => () => undefined;

/** The link's token: `undefined` while rendering on the server, `null` when the link has none. */
export function useFragmentToken(): string | null | undefined {
  return useSyncExternalStore(subscribe, readToken, () => undefined);
}

/** Test hook: forget the captured token. */
export function resetFragmentToken(): void {
  captured = undefined;
}
