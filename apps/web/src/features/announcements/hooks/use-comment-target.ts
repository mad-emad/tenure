"use client";

import { useSyncExternalStore } from "react";

const fragment = /^#comment-([0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12})$/i;

/** The comment a `#comment-<id>` fragment names, or null (NTF kinds table, `MentionedInAnnouncement`). */
export function commentIdFromHash(hash: string): string | null {
  return fragment.exec(hash)?.[1]?.toLowerCase() ?? null;
}

function subscribe(onChange: () => void) {
  window.addEventListener("hashchange", onChange);
  return () => window.removeEventListener("hashchange", onChange);
}

const read = () => commentIdFromHash(window.location.hash);

/** The comment the address bar points at: a mention notification opens the post there. */
export function useCommentTarget(): string | null {
  return useSyncExternalStore(subscribe, read, () => null);
}
