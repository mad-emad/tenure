"use client";

import { useId } from "react";
import { markPath, wordPath } from "@/components/shared/wordmark";

// The wordmark's box is 837 × 256; its outlines run from y 18 (the top of the sun) to y 237.
const width = 837;
const empty = 246;
const full = 8;
const wavelength = 186;
const amplitude = 9;

// A row of smooth crests from one wavelength before the box to one after it, filled down to well
// below the box, so sliding it left by one wavelength loops without a seam.
function wavePath(): string {
  let d = `M ${String(-wavelength)} 0 Q ${String(-wavelength * 0.75)} ${String(-amplitude)} ${String(-wavelength / 2)} 0`;
  for (let x = 0; x <= width + wavelength; x += wavelength / 2) {
    d += ` T ${String(x)} 0`;
  }
  return `${d} V 300 H ${String(-wavelength)} Z`;
}

const wave = wavePath();

/**
 * The wordmark filling with liquid while a demo is set up (09-demo.md §2.2): the outlines stay
 * faint, and two waves, the back one lighter, rise inside them with `progress` (0 to 1). The
 * waves only drift sideways when motion is welcome; the level rises either way.
 */
export function LiquidWordmark({ progress }: { progress: number }) {
  const clip = useId();
  const level = empty - Math.min(Math.max(progress, 0), 1) * (empty - full);
  return (
    <svg
      role="img"
      aria-label="Tenure"
      viewBox={`0 0 ${String(width)} 256`}
      className="liquid-wordmark w-28 md:w-32"
    >
      <defs>
        <clipPath id={clip}>
          <path d={markPath} />
          <path d={wordPath} />
        </clipPath>
      </defs>
      <g fill="currentColor" className="opacity-15">
        <path d={markPath} />
        <path d={wordPath} />
      </g>
      <g clipPath={`url(#${clip})`} fill="currentColor">
        <g className="liquid-level" style={{ transform: `translateY(${String(level)}px)` }}>
          <path d={wave} className="liquid-wave liquid-wave-back opacity-40" />
          <path d={wave} className="liquid-wave liquid-wave-front" />
        </g>
      </g>
    </svg>
  );
}
