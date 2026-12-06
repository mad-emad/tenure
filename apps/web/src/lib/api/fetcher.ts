import { ApiError, type ProblemDetails } from "@/lib/api/problem";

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
  const body: unknown = response.status === 204 || text === "" ? undefined : JSON.parse(text);
  if (!response.ok) {
    throw new ApiError(response.status, toProblem(body));
  }
  // oxlint-disable-next-line typescript/no-unsafe-type-assertion -- the generated client types each body from the contract (API-73)
  return body as T;
}

function toProblem(body: unknown): ProblemDetails {
  return typeof body === "object" && body !== null ? body : {};
}
