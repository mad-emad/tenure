"use client";

import { useQueryClient } from "@tanstack/react-query";
import { createContext, type ReactNode, useContext, useEffect } from "react";
import { readSession } from "@/lib/api/contract";
import { leaveIfUnauthenticated } from "@/lib/api/query-client";
import type { Session } from "@/lib/session/session";

const SessionContext = createContext<Session | null>(null);

// The session read on the server, given to client components (WEB-21). When the tab regains
// focus the session is read again: the page reloads if another person signed in meanwhile, and a
// `401` clears the cache and leaves for "This demo has ended" or sign-in (04-security.md SEC-14).
export function SessionProvider({ session, children }: { session: Session; children: ReactNode }) {
  const queryClient = useQueryClient();
  useEffect(() => {
    async function recheck() {
      try {
        const current = await readSession();
        if (current.user.id !== session.user.id) {
          window.location.reload();
        }
      } catch (error) {
        // Anything but a 401 (a network error, a restart) leaves the page as it is.
        leaveIfUnauthenticated(error, queryClient);
      }
    }
    function onFocus() {
      void recheck();
    }
    window.addEventListener("focus", onFocus);
    return () => window.removeEventListener("focus", onFocus);
  }, [session.user.id, queryClient]);

  return <SessionContext value={session}>{children}</SessionContext>;
}

export function useSession(): Session {
  const session = useContext(SessionContext);
  if (session === null) {
    throw new Error("useSession must be used inside the signed-in layout.");
  }
  return session;
}
