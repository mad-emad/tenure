import { afterEach, describe, expect, it, vi } from "vitest";
import { GET, POST } from "./route";

// The forwarding of 05-architecture.md WEB-13 to WEB-15: what goes to the API and what comes back.
afterEach(() => {
  vi.unstubAllGlobals();
});

function stubFetch(response: Response) {
  const calls: { url: string; init: RequestInit }[] = [];
  vi.stubGlobal(
    "fetch",
    vi.fn((url: URL, init: RequestInit) => {
      calls.push({ url: url.toString(), init });
      return Promise.resolve(response);
    }),
  );
  return calls;
}

describe("the API forwarding route", () => {
  it("sends the path and query to the API without the host and hop-by-hop headers", async () => {
    const calls = stubFetch(new Response(null, { status: 204 }));

    const response = await GET(
      new Request("http://localhost:3000/api/v1/leave-requests?page=2", {
        headers: { host: "localhost:3000", connection: "keep-alive", cookie: "a=1" },
      }),
    );

    expect(response.status).toBe(204);
    const [call] = calls;
    expect(call?.url).toBe("http://api:8080/api/v1/leave-requests?page=2");
    const sent = new Headers(call?.init.headers);
    expect(sent.get("host")).toBeNull();
    expect(sent.get("connection")).toBeNull();
    expect(sent.get("cookie")).toBe("a=1");
    expect(call?.init.body).toBeNull();
  });

  it("streams a body and keeps every Set-Cookie of the answer", async () => {
    const answer = new Response("{}", { status: 200 });
    answer.headers.append("set-cookie", "a=1; Path=/");
    answer.headers.append("set-cookie", "b=2; Path=/");
    const calls = stubFetch(answer);

    const response = await POST(
      new Request("http://localhost:3000/api/v1/session", { method: "POST", body: "{}" }),
    );

    expect(calls[0]?.init.body).not.toBeNull();
    expect(response.headers.getSetCookie()).toEqual(["a=1; Path=/", "b=2; Path=/"]);
  });

  it("drops the encoding and length of a body fetch has already decoded", async () => {
    stubFetch(
      new Response("{}", {
        status: 200,
        headers: { "content-encoding": "gzip", "content-length": "20" },
      }),
    );

    const response = await GET(new Request("http://localhost:3000/api/v1/session"));

    expect(response.headers.get("content-encoding")).toBeNull();
    expect(response.headers.get("content-length")).toBeNull();
  });

  it("answers 502 with a problem body when the API cannot be reached", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn(() => Promise.reject(new TypeError("fetch failed"))),
    );

    const response = await GET(new Request("http://localhost:3000/api/v1/session"));

    expect(response.status).toBe(502);
    expect(response.headers.get("content-type")).toBe("application/problem+json");
    expect(await response.json()).toMatchObject({ status: 502 });
  });
});
