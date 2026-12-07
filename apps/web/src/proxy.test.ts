import { NextRequest } from "next/server";
import { describe, expect, it } from "vitest";
import { routes } from "@/lib/routes";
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
  it("is the policy of SEC-63, with unsafe-eval only in development", () => {
    expect(contentSecurityPolicy("n", false)).toBe(
      "default-src 'self'; script-src 'self' 'nonce-n' 'strict-dynamic'; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; font-src 'self'; connect-src 'self'; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'",
    );
    expect(contentSecurityPolicy("n", true)).toContain("'strict-dynamic' 'unsafe-eval'");
  });

  it("keeps robots out of everything but the landing page", () => {
    expect(pageHeaders("/", "csp")["X-Robots-Tag"]).toBeUndefined();
    expect(pageHeaders("/sign-in", "csp")["X-Robots-Tag"]).toBe("noindex, nofollow");
  });
});
