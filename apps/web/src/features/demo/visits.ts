export interface VisitCounterSettings {
  /** Origin of the operator's own Umami. */
  collector: string;
  websiteId: string;
}

let lastUrl: string | null = null;

/**
 * Reports a page view of a public demo page to the operator's own Umami (09-demo.md DEMO-73).
 * A beacon, so no script from another host runs here; it stores nothing in the browser.
 */
export function countVisit(pathname: string, { collector, websiteId }: VisitCounterSettings): void {
  const url = `${pathname}${location.search}`;
  if (navigator.doNotTrack === "1" || url === lastUrl) {
    return;
  }
  const payload = {
    website: websiteId,
    hostname: location.hostname,
    language: navigator.language,
    referrer: lastUrl ?? document.referrer,
    screen: `${screen.width}x${screen.height}`,
    title: document.title,
    url,
  };
  lastUrl = url;
  navigator.sendBeacon(`${collector}/api/send`, JSON.stringify({ type: "event", payload }));
}
