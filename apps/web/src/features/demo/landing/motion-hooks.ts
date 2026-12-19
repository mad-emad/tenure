"use client";

import { type RefObject, useEffect, useEffectEvent, useState } from "react";
import { pinned, travel } from "./scroll-math";

// The landing page's motion is CSS (10-interface.md PERF-07); these hooks only tell the CSS
// where the page is. They write to the DOM directly, so scrolling never re-renders React.

/**
 * Keeps `--progress` (0..1) on an element in step with the scroll, once per frame. "travel" runs
 * while the element crosses the viewport; "pinned" runs over the scroll that a sticky child of a
 * tall element stays put. `onChange` hears each new value, for canvases and step counters.
 */
export function useScrollProgress(
  ref: RefObject<HTMLElement | null>,
  mode: "travel" | "pinned" = "travel",
  onChange?: (progress: number) => void,
) {
  const report = useEffectEvent((progress: number) => {
    onChange?.(progress);
  });
  useEffect(() => {
    const element = ref.current;
    if (element === null) return undefined;
    let frame = 0;
    let last = -1;
    const measure = () => {
      frame = 0;
      const box = element.getBoundingClientRect();
      const of = mode === "pinned" ? pinned : travel;
      const progress = of(box.top, box.height, window.innerHeight);
      if (Math.abs(progress - last) < 0.0005) return;
      last = progress;
      element.style.setProperty("--progress", progress.toFixed(4));
      report(progress);
    };
    const schedule = () => {
      if (frame === 0) frame = requestAnimationFrame(measure);
    };
    measure();
    window.addEventListener("scroll", schedule, { passive: true });
    window.addEventListener("resize", schedule);
    return () => {
      window.removeEventListener("scroll", schedule);
      window.removeEventListener("resize", schedule);
      if (frame !== 0) cancelAnimationFrame(frame);
    };
  }, [ref, mode]);
}

/**
 * Whether an element's content is wider than its box, kept current as the box changes size. A
 * strip that scrolls sideways is a stop for the keyboard only while this is true.
 */
export function useOverflows(ref: RefObject<HTMLElement | null>): boolean {
  const [overflows, setOverflows] = useState(false);
  useEffect(() => {
    const element = ref.current;
    if (element === null) return undefined;
    const observer = new ResizeObserver(() => {
      setOverflows(element.scrollWidth > element.clientWidth + 1);
    });
    observer.observe(element);
    return () => {
      observer.disconnect();
    };
  }, [ref]);
  return overflows;
}

/**
 * Whether an element has been on screen yet: false until it first comes into view, true from then
 * on. A design's CSS plays an entrance once on it; scrolling back never replays it.
 */
export function useSeen(ref: RefObject<HTMLElement | null>, rootMargin = "0px"): boolean {
  const [seen, setSeen] = useState(false);
  useEffect(() => {
    const element = ref.current;
    if (element === null) return undefined;
    const observer = new IntersectionObserver(
      (entries) => {
        if (entries.some((entry) => entry.isIntersecting)) {
          setSeen(true);
          observer.disconnect();
        }
      },
      { rootMargin },
    );
    observer.observe(element);
    return () => {
      observer.disconnect();
    };
  }, [ref, rootMargin]);
  return seen;
}
