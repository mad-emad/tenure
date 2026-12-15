// The arithmetic of dragging a drawer (UI-60), kept pure so the feel is tested, not guessed.

/** How far, as a share of its height, a drawer is dragged down before letting go closes it. */
const dismissShare = 0.25;

/** A flick: a release moving down at least this fast (px per ms, 500 px/s) closes the drawer. */
const flickVelocity = 0.5;

/** The most an upward drag moves the drawer, however far the finger goes. */
const stretch = 48;

/**
 * Whether letting go closes the drawer or springs it back. It closes when it was dragged past a
 * quarter of its height, unless the finger was already pushing it back up quickly, or when it was
 * flicked down from anywhere below where it rests. Distance alone would ignore a short, fast flick.
 */
export function drawerRelease({
  offset,
  height,
  velocity,
}: {
  /** Pixels below its resting place; negative when pulled up. */
  offset: number;
  height: number;
  /** Pixels per millisecond at release, positive downward. */
  velocity: number;
}): "dismiss" | "settle" {
  if (offset <= 0 || velocity <= -flickVelocity) {
    return "settle";
  }
  if (velocity >= flickVelocity) {
    return "dismiss";
  }
  return offset >= height * dismissShare ? "dismiss" : "settle";
}

/**
 * Where the drawer sits for a drag of `distance` pixels from its resting place: 1:1 downward, and
 * against a rubber band upward, so it gives a little and then stops, as there is nothing above.
 */
export function drawerOffset(distance: number): number {
  if (distance >= 0) {
    return distance;
  }
  return -stretch * (1 - 1 / (1 + (-distance * 0.55) / stretch));
}

/** The backdrop's opacity for an offset: it fades as the drawer leaves, and stays full above. */
export function backdropOpacity(offset: number, height: number): number {
  if (offset <= 0 || height <= 0) {
    return 1;
  }
  return Math.max(0, 1 - offset / height);
}

export type DragSample = { time: number; y: number };

/** The velocity over the last 100 ms of samples, in px per ms, positive downward. */
export function releaseVelocity(samples: readonly DragSample[]): number {
  const last = samples.at(-1);
  if (last === undefined) {
    return 0;
  }
  const first = samples.find((sample) => last.time - sample.time <= 100) ?? last;
  const time = last.time - first.time;
  return time <= 0 ? 0 : (last.y - first.y) / time;
}
