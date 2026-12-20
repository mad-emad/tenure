import { NextRequest } from "next/server";
import { afterEach, describe, expect, it, vi } from "vitest";
import { routes } from "@/lib/routes";
import { nonceHeader } from "@/lib/session/cookie";
import nextConfig from "../next.config";
import { config, contentSecurityPolicy, isSignedInPath, pageHeaders, proxy } from "./proxy";

const request = (path: string, cookie?: string) =>
  new NextRequest(new URL(path, "http://localhost:3000"), {
    headers: cookie === undefined ? {} : { cookie },
  });

describe("proxy (05-architecture.md WEB-16)", () => {
  it("sends a signed-in page without the cookie to sign in", () => {
    const response = proxy(request("/leave?status=approved"));
    expect(response.status).toBe(307);
    expect(response.headers.get("location")).toBe(
      "http://localhost:3000/sign-in?next=%2Fleave%3Fstatus%3Dapproved",
    );
  });

  it.each(["tenure_session=x", "__Host-tenure_session=x"])(
    "lets a signed-in page through with %s",
    (cookie) => {
      const response = proxy(request("/leave", cookie));
      expect(response.headers.get("location")).toBeNull();
      expect(response.headers.get("x-middleware-request-x-tenure-path")).toBe("/leave");
    },
  );

  it.each([
    "/",
    "/sign-in",
    "/forgot-password",
    "/reset-password",
    "/activate",
    "/setup",
    "/demo",
    "/demo/ended",
  ])("lets the public page %s through", (path) => {
    expect(proxy(request(path)).headers.get("location")).toBeNull();
  });

  it.each(["/does-not-exist", "/sign-in/extra", "/components"])(
    "lets the unknown or public URL %s through to its page or the not-found page",
    (path) => {
      const response = proxy(request(path));
      expect(response.headers.get("location")).toBeNull();
      expect(response.headers.get("x-middleware-request-x-tenure-path")).toBe(path);
    },
  );

  it.each([routes.home, routes.admin.dashboard, routes.team.calendar, routes.person("p1")])(
    "treats %s as a signed-in page",
    (path) => {
      expect(isSignedInPath(path)).toBe(true);
    },
  );

  it("sends an unknown URL inside a signed-in area to sign in", () => {
    expect(proxy(request("/admin/nothing-here")).headers.get("location")).toBe(
      "http://localhost:3000/sign-in?next=%2Fadmin%2Fnothing-here",
    );
  });

  it("gives every page a fresh nonce in its CSP", () => {
    const first = proxy(request("/sign-in")).headers.get("content-security-policy") ?? "";
    const second = proxy(request("/sign-in")).headers.get("content-security-policy") ?? "";
    expect(first).toMatch(/script-src 'self' 'nonce-[^']+' 'strict-dynamic'/);
    expect(first).not.toBe(second);
  });

  it("does not run for the API, static files, the health check or the metadata files", () => {
    const [matcher = ""] = config.matcher;
    const pattern = new RegExp(`^${matcher}$`);
    for (const path of [
      "/api/v1/session",
      "/_next/static/a.js",
      "/health",
      "/icon.svg",
      "/icon2.png",
      "/manifest.webmanifest",
    ]) {
      expect(pattern.test(path)).toBe(false);
    }
    for (const path of ["/", "/leave", "/admin/dashboard"]) {
      expect(pattern.test(path)).toBe(true);
    }
  });
});

describe("page headers (04-security.md SEC-63)", () => {
  afterEach(() => {
    vi.unstubAllEnvs();
    vi.resetModules();
  });

  it("is the policy of SEC-63, with unsafe-eval only in development", () => {
    expect(contentSecurityPolicy("n", false)).toBe(
      "default-src 'self'; script-src 'self' 'nonce-n' 'strict-dynamic'; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; font-src 'self'; connect-src 'self'; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'",
    );
    expect(contentSecurityPolicy("n", true)).toContain("'strict-dynamic' 'unsafe-eval'");
  });

  it("lets only the public demo pages reach the operator's visit counter (DEMO-73)", async () => {
    vi.stubEnv("DEMO_VISITS_URL", "https://stats.example.com/");
    vi.stubEnv("DEMO_VISITS_WEBSITE_ID", "00000000-0000-4000-8000-000000000001");
    vi.resetModules();
    const counted = await import("./proxy");
    const connect = (page: NextRequest) =>
      (counted.proxy(page).headers.get("content-security-policy") ?? "")
        .split("; ")
        .find((directive) => directive.startsWith("connect-src"));
    for (const path of ["/", "/demo", "/demo/ended"]) {
      expect(connect(request(path))).toBe("connect-src 'self' https://stats.example.com");
    }
    for (const path of ["/sign-in", "/setup", "/does-not-exist"]) {
      expect(connect(request(path))).toBe("connect-src 'self'");
    }
    expect(connect(request("/leave", "tenure_session=x"))).toBe("connect-src 'self'");
  });

  it("keeps robots out of everything but the landing page", () => {
    expect(pageHeaders("/", "csp")["X-Robots-Tag"]).toBeUndefined();
    expect(pageHeaders("/sign-in", "csp")["X-Robots-Tag"]).toBe("noindex, nofollow");
  });

  it("sets every page header of SEC-63 with its exact value", () => {
    expect(pageHeaders("/leave", "the-csp")).toEqual({
      "Content-Security-Policy": "the-csp",
      "X-Content-Type-Options": "nosniff",
      "Referrer-Policy": "same-origin",
      "X-Frame-Options": "DENY",
      "Permissions-Policy": "camera=(), microphone=(), geolocation=(), payment=(), usb=()",
      "Cross-Origin-Opener-Policy": "same-origin",
      "Cache-Control": "private, no-store, no-transform",
      "X-Robots-Tag": "noindex, nofollow",
    });
  });

  it("allows no inline or remote script, only the nonce (SEC-64)", () => {
    const script =
      contentSecurityPolicy("abc", false)
        .split("; ")
        .find((directive) => directive.startsWith("script-src")) ?? "";
    expect(script).toBe("script-src 'self' 'nonce-abc' 'strict-dynamic'");
    expect(contentSecurityPolicy("abc", false)).not.toContain("unsafe-eval");
  });

  it.each([
    ["a page let through", request("/leave", "tenure_session=x")],
    ["the sign-in redirect", request("/leave")],
    ["the landing page", request("/")],
  ])("sends the headers on %s, with the nonce the page renders with", (_, page) => {
    const response = proxy(page);
    const csp = response.headers.get("content-security-policy") ?? "";
    const expected = pageHeaders(page.nextUrl.pathname, csp);
    for (const [name, value] of Object.entries(expected)) {
      expect(response.headers.get(name)).toBe(value);
    }
    expect(csp).toMatch(/'nonce-[^']+'/);
    expect(response.headers.get("server")).toBeNull();
    expect(response.headers.get("x-powered-by")).toBeNull();
    // The web container does not know whether the public URL is https, so it sends no HSTS; the
    // proxy in front of it does (08-self-hosting.md HOST-03).
    expect(response.headers.get("strict-transport-security")).toBeNull();
  });

  it("gives the framework the same nonce and policy it sends", () => {
    const response = proxy(request("/sign-in"));
    const csp = response.headers.get("content-security-policy") ?? "";
    const nonce = response.headers.get(`x-middleware-request-${nonceHeader}`);
    expect(nonce).toBeTruthy();
    expect(csp).toContain(`'nonce-${nonce}'`);
    expect(response.headers.get("x-middleware-request-content-security-policy")).toBe(csp);
  });

  it("turns off the framework's X-Powered-By header", () => {
    expect(nextConfig.poweredByHeader).toBe(false);
  });
});
