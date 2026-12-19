"use client";

import { type ReactNode, useRef } from "react";
import { useScrollProgress } from "../motion-hooks";

/** A section that tells its CSS how far it has scrolled into view, as `--progress`. */
export function Sunrise({ className, children }: { className?: string; children: ReactNode }) {
  const ref = useRef<HTMLElement>(null);
  useScrollProgress(ref, "travel");
  return (
    <section ref={ref} className={className}>
      {children}
    </section>
  );
}
