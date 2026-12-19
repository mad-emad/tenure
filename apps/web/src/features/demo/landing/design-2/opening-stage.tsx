"use client";

import { type ReactNode, useRef } from "react";
import { useScrollProgress } from "../motion-hooks";

/**
 * The opening's window. It only tells its stylesheet how far the page has scrolled (`--progress`),
 * so the sun and the page in it can rise as the window leaves.
 */
export function OpeningStage({ className, children }: { className?: string; children: ReactNode }) {
  const ref = useRef<HTMLDivElement>(null);
  useScrollProgress(ref, "travel");
  return (
    <div ref={ref} className={className}>
      {children}
    </div>
  );
}
