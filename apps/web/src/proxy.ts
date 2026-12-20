import { type NextRequest, NextResponse } from "next/server";
import { env, isDevelopment } from "@/lib/env";
import { routes, signInWithNext } from "@/lib/routes";
import { hasSessionCookie, nonceHeader, pathHeader } from "@/lib/session/cookie";

// The request boundary (05-architecture.md WEB-16): a fresh CSP nonce for every page, the static
// response headers of 04-security.md SEC-63, and the sign-in redirect for a signed-in page asked
// for without the session cookie. It never calls the API and never decodes the cookie.

const publicPaths: string[] = [
  routes.landing,
  routes.demo,
  routes.demoEnded,
  routes.signIn,
  routes.forgotPassword,
  routes.resetPassword,
  routes.activate,
  routes.setup,
];

// The only pages that may reach the operator's visit counter (09-demo.md DEMO-73).
const countedPaths = new Set<string>([routes.landing, routes.demo, routes.demoEnded]);

const firstSegment = (path: string): string => path.split("/")[1] ?? "";

type RouteTree = string | ((id: string) => string) | { [key: string]: RouteTree };

function routePaths(value: RouteTree): string[] {
  if (typeof value === "string") {
    return [value];
  }
  if (typeof value === "function") {
    return [value("id")];
  }
  return Object.values(value).flatMap(routePaths);
}

// The first path segments of the signed-in group (`home`, `leave`, `admin`, ...), from the route
// registry. Only these redirect without the cookie; any other unknown URL reaches the root
// not-found page with a 404 (WEB-39).
const publicSegments = new Set(publicPaths.map(firstSegment));
const signedInSegments = new Set(
  routePaths(routes)
    .map(firstSegment)
    .filter((segment) => !publicSegments.has(segment)),
);

/** Whether a path lies inside the signed-in group `(app)` (WEB-16). */
export function isSignedInPath(pathname: string): boolean {
  return signedInSegments.has(firstSegment(pathname));
}

export function contentSecurityPolicy(
  nonce: string,
  development: boolean,
  collector?: string,
): string {
  const script = `script-src 'self' 'nonce-${nonce}' 'strict-dynamic'${development ? " 'unsafe-eval'" : ""}`;
  return [
    "default-src 'self'",
    script,
    "style-src 'self' 'unsafe-inline'",
    "img-src 'self' data: blob:",
    "font-src 'self'",
    `connect-src 'self'${collector === undefined ? "" : ` ${collector}`}`,
    "object-src 'none'",
    "base-uri 'self'",
    "form-action 'self'",
    "frame-ancestors 'none'",
  ].join("; ");
}

// SEC-63's page headers. HSTS is left out: the web container does not know the public URL, so
// the proxy in front of it sets HSTS (08-self-hosting.md HOST-03). `no-transform` keeps a CDN from
// rewriting the HTML: one that hides email addresses adds a script the CSP refuses and changes
// the text React hydrates.
export function pageHeaders(pathname: string, csp: string): Record<string, string> {
  return {
    "Content-Security-Policy": csp,
    "X-Content-Type-Options": "nosniff",
    "Referrer-Policy": "same-origin",
    "X-Frame-Options": "DENY",
    "Permissions-Policy": "camera=(), microphone=(), geolocation=(), payment=(), usb=()",
    "Cross-Origin-Opener-Policy": "same-origin",
    "Cache-Control": "private, no-store, no-transform",
    ...(pathname === routes.landing ? {} : { "X-Robots-Tag": "noindex, nofollow" }),
  };
}

export function proxy(request: NextRequest): NextResponse {
  const { pathname, search } = request.nextUrl;
  const nonce = btoa(crypto.randomUUID());
  const collector = countedPaths.has(pathname) ? env.DEMO_VISITS_URL : undefined;
  const csp = contentSecurityPolicy(nonce, isDevelopment, collector);
  const headers = pageHeaders(pathname, csp);

  if (isSignedInPath(pathname) && !hasSessionCookie(request.cookies)) {
    const response = NextResponse.redirect(
      new URL(signInWithNext(`${pathname}${search}`), request.url),
    );
    for (const [name, value] of Object.entries(headers)) {
      response.headers.set(name, value);
    }
    return response;
  }

  const requestHeaders = new Headers(request.headers);
  requestHeaders.set(nonceHeader, nonce);
  requestHeaders.set(pathHeader, `${pathname}${search}`);
  requestHeaders.set("Content-Security-Policy", csp);
  const response = NextResponse.next({ request: { headers: requestHeaders } });
  for (const [name, value] of Object.entries(headers)) {
    response.headers.set(name, value);
  }
  return response;
}

export const config = {
  matcher: [
    "/((?!api/|_next/static|_next/image|health|icon[.]svg|apple-icon[.]png|icon[0-9][.]png|manifest[.]webmanifest).*)",
  ],
};
