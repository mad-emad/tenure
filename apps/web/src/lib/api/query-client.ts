import { MutationCache, QueryCache, QueryClient } from "@tanstack/react-query";
import { ApiError } from "@/lib/api/problem";
import { routes, signInWithNext } from "@/lib/routes";

// 401 means the session is gone: the cache is cleared and the browser leaves the page once
// (05-architecture.md WEB-19, 04-security.md SEC-14). A wrong password on sign-in is also a 401,
// but it belongs to the form.
let leaving = false;

/**
 * Clears the cache and leaves for "This demo has ended" or sign-in when `error` is a `401`; the
 * query client's handler and the session re-check on focus (SEC-14) both call it.
 */
export function leaveIfUnauthenticated(error: unknown, client: QueryClient): void {
  if (!(error instanceof ApiError) || error.status !== 401 || leaving) {
    return;
  }
  if (error.code === "identity.invalid_credentials") {
    return;
  }
  leaving = true;
  client.clear();
  const here = `${window.location.pathname}${window.location.search}`;
  window.location.assign(error.code === "demo.expired" ? routes.demoEnded : signInWithNext(here));
}

/** Whether a failed query is tried again: once for network errors and 5xx, never otherwise. */
function shouldRetry(failureCount: number, error: unknown): boolean {
  if (error instanceof ApiError && error.status < 500) {
    return false;
  }
  return failureCount < 1;
}

/** One client per browser tab, created by the root providers. */
export function createQueryClient(): QueryClient {
  const client: QueryClient = new QueryClient({
    queryCache: new QueryCache({ onError: (error) => leaveIfUnauthenticated(error, client) }),
    mutationCache: new MutationCache({
      onError: (error) => leaveIfUnauthenticated(error, client),
    }),
    defaultOptions: {
      queries: { staleTime: 30_000, retry: shouldRetry, refetchOnWindowFocus: true },
    },
  });
  return client;
}
