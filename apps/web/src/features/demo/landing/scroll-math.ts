// The arithmetic behind the landing designs' scroll effects, kept apart from the DOM so it can be
// tested. Every result is clamped to 0..1.

const clamp = (value: number) => Math.min(1, Math.max(0, value));

/**
 * How far a box has travelled through the viewport: 0 as its top edge enters at the bottom, 1 as
 * its bottom edge leaves at the top. `top` is the box's distance from the viewport's top.
 */
export function travel(top: number, height: number, viewport: number): number {
  const span = height + viewport;
  return span <= 0 ? 0 : clamp((viewport - top) / span);
}

/**
 * Progress through a tall box whose content is pinned (sticky) inside it: 0 when the box's top
 * reaches the viewport's top, 1 when its bottom reaches the viewport's bottom.
 */
export function pinned(top: number, height: number, viewport: number): number {
  const span = height - viewport;
  if (span <= 0) return top <= 0 ? 1 : 0;
  return clamp(-top / span);
}

/** The part of 0..1 between `from` and `to`, stretched back to 0..1: one beat of a longer scroll. */
export function segment(progress: number, from: number, to: number): number {
  return to <= from ? (progress >= to ? 1 : 0) : clamp((progress - from) / (to - from));
}

/** Which of `count` equal steps a progress falls in, from 0 to `count - 1`. */
export function stepOf(progress: number, count: number): number {
  return count <= 1 ? 0 : Math.min(count - 1, Math.floor(clamp(progress) * count));
}
