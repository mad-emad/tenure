import { MutationCache, QueryCache, QueryClient } from "@tanstack/react-query";
import { ApiError } from "@/lib/api/problem";
import { routes, signInWithNext } from "@/lib/routes";

// 401 means the session is gone: the cache is cleared and the browser leaves the page once
// (05-architecture.md WEB-19, 04-security.md SEC-14). A wrong password on sign-in is also a 401,
// but it belongs to the form.
let leaving = false;

function onError(error: unknown, client: () => QueryClient) {
  if (!(error instanceof ApiError) || error.status !== 401 || leaving) {
    return;
  }
  if (error.code === "identity.invalid_credentials") {
    return;
  }
  leaving = true;
  client().clear();
  const here = `${window.location.pathname}${window.location.search}`;
  window.location.assign(error.code === "demo.expired" ? routes.demoEnded : signInWithNext(here));
}

/** Whether a failed query is tried again: once for network errors and 5xx, never otherwise. */
export function shouldRetry(failureCount: number, error: unknown): boolean {
  if (error instanceof ApiError && error.status < 500) {
    return false;
  }
  return failureCount < 1;
}

/** One client per browser tab, created by the root providers. */
export function createQueryClient(): QueryClient {
  const client: QueryClient = new QueryClient({
    queryCache: new QueryCache({ onError: (error) => onError(error, () => client) }),
    mutationCache: new MutationCache({ onError: (error) => onError(error, () => client) }),
    defaultOptions: {
      queries: { staleTime: 30_000, retry: shouldRetry, refetchOnWindowFocus: true },
    },
  });
  return client;
}
