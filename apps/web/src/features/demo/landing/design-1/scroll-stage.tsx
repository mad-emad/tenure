"use client";

import { type ReactNode, useRef } from "react";
import { useInView, useScrollProgress } from "../motion-hooks";

/**
 * A box that tells its CSS how far it has travelled through the viewport (`--progress`, 0 to 1,
 * written to the element without re-rendering). The design's CSS turns that into motion.
 */
export function ScrollStage({
  className,
  children,
}: {
  className: string | undefined;
  children: ReactNode;
}) {
  const ref = useRef<HTMLDivElement>(null);
  useScrollProgress(ref, "travel");
  return (
    <div ref={ref} className={className}>
      {children}
    </div>
  );
}

/**
 * A box that knows whether it has been seen: `data-seen` turns on the first time most of it is on
 * screen and stays on, so the CSS can play a short sequence once.
 */
export function SeenStage({
  className,
  children,
}: {
  className: string | undefined;
  children: ReactNode;
}) {
  const ref = useRef<HTMLDivElement>(null);
  const inView = useInView(ref, "0px 0px -25% 0px");
  return (
    <div ref={ref} className={className} data-seen={inView ? "true" : undefined}>
      {children}
    </div>
  );
}
