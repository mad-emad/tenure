import type { ProblemDetails } from "@/lib/api/generated/model";
import { ApiError } from "@/lib/api/problem";

/**
 * The error of every generated hook. Orval writes it as `ErrorType<ProblemDetails>` from the
 * contract's problem responses (§3.5); what `apiFetch` throws is an `ApiError` carrying that body.
 */
// oxlint-disable-next-line eslint/no-unused-vars -- Orval passes the body type; ApiError carries it
export type ErrorType<_Problem extends ProblemDetails> = ApiError;

// The one function every generated request goes through (05-architecture.md API-73): same
// origin, the headers the generated call passes, ProblemDetails turned into ApiError.
export async function apiFetch<T>(url: string, options: RequestInit): Promise<T> {
  const headers = new Headers(options.headers);
  headers.set("Accept", "application/json");
  if (options.body !== undefined && options.body !== null && !(options.body instanceof FormData)) {
    headers.set("Content-Type", "application/json");
  }
  const response = await fetch(url, { ...options, headers, credentials: "same-origin" });
  const text = await response.text();
  const body: unknown = response.status === 204 || text === "" ? undefined : parseBody(text);
  if (!response.ok) {
    throw new ApiError(response.status, toProblem(body));
  }
  // oxlint-disable-next-line typescript/no-unsafe-type-assertion -- the generated client types each body from the contract (API-73)
  return body as T;
}

// A proxy or a crashed API may answer with a body that is not JSON; it still becomes an ApiError.
function parseBody(text: string): unknown {
  try {
    return JSON.parse(text);
  } catch {
    return undefined;
  }
}

function toProblem(body: unknown): Partial<ProblemDetails> {
  return typeof body === "object" && body !== null ? body : {};
}
