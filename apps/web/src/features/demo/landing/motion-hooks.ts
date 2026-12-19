"use client";

import { type RefObject, useEffect, useEffectEvent, useState } from "react";
import { pinned, travel } from "./scroll-math";

// The landing designs' motion is CSS (10-interface.md PERF-07); these hooks only tell the CSS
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
 * Marks each `[data-reveal]` element inside `ref` with `data-revealed` the first time it comes
 * into view; the design's CSS does the entrance. The marks are set once and never removed.
 */
export function useReveal(ref: RefObject<HTMLElement | null>, rootMargin = "0px 0px -10% 0px") {
  useEffect(() => {
    const root = ref.current;
    if (root === null) return undefined;
    const targets = root.querySelectorAll<HTMLElement>("[data-reveal]");
    const observer = new IntersectionObserver(
      (entries) => {
        for (const { isIntersecting, target } of entries) {
          if (isIntersecting && target instanceof HTMLElement) {
            target.dataset["revealed"] = "true";
            observer.unobserve(target);
          }
        }
      },
      { rootMargin, threshold: 0.12 },
    );
    for (const target of targets) observer.observe(target);
    return () => {
      observer.disconnect();
    };
  }, [ref, rootMargin]);
}

/** Whether an element is on screen now, for starting and pausing a design's self-playing parts. */
export function useInView(ref: RefObject<HTMLElement | null>, rootMargin = "0px"): boolean {
  const [inView, setInView] = useState(false);
  useEffect(() => {
    const element = ref.current;
    if (element === null) return undefined;
    const observer = new IntersectionObserver(
      (entries) => {
        const entry = entries.at(-1);
        if (entry !== undefined) setInView(entry.isIntersecting);
      },
      { rootMargin },
    );
    observer.observe(element);
    return () => {
      observer.disconnect();
    };
  }, [ref, rootMargin]);
  return inView;
}
