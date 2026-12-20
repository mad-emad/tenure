import { env } from "@/lib/env";

// Hop-by-hop headers describe one connection, not the request; Node's fetch refuses some of them.
const hopByHop = [
  "connection",
  "keep-alive",
  "proxy-connection",
  "transfer-encoding",
  "upgrade",
  "te",
  "trailer",
];

// Forwards /api/v1/* to the API on the private network, reading the target per request
// (05-architecture.md WEB-13 to WEB-15). Method, path, query, headers, cookies and body go in
// unchanged; status, headers (Set-Cookie included) and body come back unchanged.
async function forward(request: Request): Promise<Response> {
  const url = new URL(request.url);
  const target = new URL(url.pathname + url.search, env.API_INTERNAL_URL);
  const headers = new Headers(request.headers);
  headers.delete("host");
  for (const name of hopByHop) {
    headers.delete(name);
  }
  const hasBody = request.method !== "GET" && request.method !== "HEAD";
  let upstream: Response;
  try {
    upstream = await fetch(target, {
      method: request.method,
      headers,
      body: hasBody ? request.body : null,
      // Streams the body, uploads included.
      ...(hasBody ? { duplex: "half" } : {}),
      redirect: "manual",
      cache: "no-store",
      // A request the browser gave up on stops upstream too.
      signal: request.signal,
    });
  } catch {
    // The API is restarting or unreachable: answer as the API answers, so the page shows a message.
    return Response.json(
      { status: 502, title: "The service is not reachable. Try again in a moment." },
      { status: 502, headers: { "content-type": "application/problem+json" } },
    );
  }
  const responseHeaders = new Headers(upstream.headers);
  for (const name of hopByHop) {
    responseHeaders.delete(name);
  }
  // fetch has already decoded a compressed body, so its encoding and length no longer apply.
  if (responseHeaders.has("content-encoding")) {
    responseHeaders.delete("content-encoding");
    responseHeaders.delete("content-length");
  }
  return new Response(upstream.body, { status: upstream.status, headers: responseHeaders });
}

export { forward as GET, forward as POST, forward as PUT, forward as DELETE };
