import { type NextRequest, NextResponse } from "next/server";
import { isDevelopment } from "@/lib/env";
import { routes, signInWithNext } from "@/lib/routes";
import { hasSessionCookie, nonceHeader, pathHeader } from "@/lib/session/cookie";

// The request boundary (05-architecture.md WEB-16): a fresh CSP nonce for every page, the static
// response headers of 04-security.md SEC-63, and the sign-in redirect for a signed-in page asked
// for without the session cookie. It never calls the API and never decodes the cookie.

const publicPaths = new Set<string>([
  routes.landing,
  routes.demo,
  routes.demoEnded,
  routes.signIn,
  routes.forgotPassword,
  routes.resetPassword,
  routes.activate,
  routes.setup,
  "/components",
]);

export function contentSecurityPolicy(nonce: string, development: boolean): string {
  const script = `script-src 'self' 'nonce-${nonce}' 'strict-dynamic'${development ? " 'unsafe-eval'" : ""}`;
  return [
    "default-src 'self'",
    script,
    "style-src 'self' 'unsafe-inline'",
    "img-src 'self' data: blob:",
    "font-src 'self'",
    "connect-src 'self'",
    "object-src 'none'",
    "base-uri 'self'",
    "form-action 'self'",
    "frame-ancestors 'none'",
  ].join("; ");
}

// SEC-63's page headers. HSTS is left out: the web container does not know the public URL
// (WP-02 report, gap G-05).
export function pageHeaders(pathname: string, csp: string): Record<string, string> {
  return {
    "Content-Security-Policy": csp,
    "X-Content-Type-Options": "nosniff",
    "Referrer-Policy": "same-origin",
    "X-Frame-Options": "DENY",
    "Permissions-Policy": "camera=(), microphone=(), geolocation=(), payment=(), usb=()",
    "Cross-Origin-Opener-Policy": "same-origin",
    ...(pathname === routes.landing ? {} : { "X-Robots-Tag": "noindex, nofollow" }),
  };
}

export function proxy(request: NextRequest): NextResponse {
  const { pathname, search } = request.nextUrl;
  const nonce = btoa(crypto.randomUUID());
  const csp = contentSecurityPolicy(nonce, isDevelopment);
  const headers = pageHeaders(pathname, csp);

  if (!publicPaths.has(pathname) && !hasSessionCookie(request.cookies)) {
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
