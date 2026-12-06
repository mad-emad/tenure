// The web container's own health check; answered here, never forwarded (08-self-hosting.md HOST-25).
export function GET(): Response {
  return new Response("ok", { status: 200, headers: { "Content-Type": "text/plain" } });
}

export const dynamic = "force-static";
