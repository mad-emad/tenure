"use client";

import { type ReactNode, useRef } from "react";
import { useReveal } from "../motion-hooks";

/** The page's `main`: marks each `[data-reveal]` figure when it first comes into view. */
export function Reveals({ children }: { children: ReactNode }) {
  const ref = useRef<HTMLElement>(null);
  useReveal(ref);
  return <main ref={ref}>{children}</main>;
}
