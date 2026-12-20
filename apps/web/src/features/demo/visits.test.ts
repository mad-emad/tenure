// @vitest-environment happy-dom
import { beforeEach, describe, expect, it, vi } from "vitest";

const settings = {
  collector: "https://stats.example.com",
  websiteId: "00000000-0000-4000-8000-000000000001",
};

const sendBeacon = vi.fn<(url: string, body: string) => boolean>(() => true);
const visits = () =>
  sendBeacon.mock.calls.map(([url, body]) => ({ url, body: JSON.parse(body) as unknown }));

describe("countVisit (09-demo.md DEMO-73)", () => {
  beforeEach(() => {
    vi.resetModules();
    sendBeacon.mockClear();
    vi.stubGlobal("navigator", { sendBeacon, language: "en-GB", doNotTrack: null });
    history.replaceState(null, "", "/?utm_source=post");
  });

  it("sends one page view with the path, and the previous page as its referrer", async () => {
    const { countVisit } = await import("./visits");
    countVisit("/", settings);
    countVisit("/", settings);
    history.replaceState(null, "", "/demo");
    countVisit("/demo", settings);
    const [first, second, ...rest] = visits();
    expect(first).toMatchObject({
      url: "https://stats.example.com/api/send",
      body: {
        type: "event",
        payload: { website: settings.websiteId, language: "en-GB", url: "/?utm_source=post" },
      },
    });
    expect(second).toMatchObject({
      body: { payload: { url: "/demo", referrer: "/?utm_source=post" } },
    });
    expect(rest).toEqual([]);
  });

  it("sends nothing for a visitor who asks not to be tracked", async () => {
    vi.stubGlobal("navigator", { sendBeacon, language: "en-GB", doNotTrack: "1" });
    const { countVisit } = await import("./visits");
    countVisit("/", settings);
    expect(sendBeacon).not.toHaveBeenCalled();
  });
});
