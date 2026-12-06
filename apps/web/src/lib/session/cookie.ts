// The session cookie's name (04-security.md SEC-08): `__Host-tenure_session` behind https,
// `tenure_session` over plain http on localhost. The web app does not know which one the API
// chose, so it accepts either.
export const sessionCookieNames = ["__Host-tenure_session", "tenure_session"] as const;

export function hasSessionCookie(cookies: { has: (name: string) => boolean }): boolean {
  return sessionCookieNames.some((name) => cookies.has(name));
}

/** The request header `proxy.ts` sets so that server layouts know the requested path. */
export const pathHeader = "x-tenure-path";

/** The request header that carries the per-request CSP nonce (04-security.md SEC-64). */
export const nonceHeader = "x-nonce";
