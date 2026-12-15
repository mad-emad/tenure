// The motion of the feature deck (feature-deck.tsx): one spring moves the deck's position, so a
// turn can be caught mid-way by a drag and a release carries the flick's speed into the settle.
// The deck rests on a card for `pace` milliseconds before it turns again, counted from the moment
// it lands, and the count starts over after every hold (a hover or a drag).

export type Spring = { omega: number; zeta: number };

/** The deck's own turn: starts from rest, critically damped, so it lands without overshoot. */
export const glide: Spring = { omega: 7, zeta: 1 };
/** The settle after a drag: a touch stiffer and lightly under-damped, for about 1% overshoot. */
export const release: Spring = { omega: 9, zeta: 0.82 };

const maxSpeed = 8;

/** One step of a damped spring pulling `x` toward `target`; `dt` in seconds. */
export function springStep(
  [x, v]: readonly [number, number],
  target: number,
  { omega, zeta }: Spring,
  dt: number,
): [number, number] {
  const pull = -omega * omega * (x - target) - 2 * zeta * omega * v;
  const next = v + pull * dt;
  return [x + next * dt, next];
}

// Runs the spring for `seconds` in small steps, and puts it at rest once it is close enough to see
// no difference.
function advance(
  start: readonly [number, number],
  target: number,
  spring: Spring,
  seconds: number,
): [number, number] {
  let state: [number, number] = [start[0], start[1]];
  for (let left = seconds; left > 0; left -= 1 / 240) {
    state = springStep(state, target, spring, Math.min(left, 1 / 240));
  }
  return Math.abs(state[0] - target) < 0.002 && Math.abs(state[1]) < 0.01 ? [target, 0] : state;
}

export type DeckMotion = {
  /** Moves to `target` on `spring`; `speed` (cards per second) replaces the current velocity. */
  turnTo: (target: number, spring?: Spring, speed?: number) => void;
  /** Stops any motion and the timer, and returns where the deck is and the card it was heading for. */
  grab: () => { position: number; heading: number };
  /** Puts the deck straight at `position`, under the pointer. */
  drag: (position: number) => void;
  hold: (on: boolean) => void;
  play: (on: boolean) => void;
  stop: () => void;
};

const reduced = () => window.matchMedia("(prefers-reduced-motion: reduce)").matches;

/** `layout` places the cards for a position; `pace` is the rest on each card, in milliseconds. */
export function deckMotion(layout: (position: number) => void, pace: number): DeckMotion {
  let state: [number, number] = [0, 0];
  let target = 0;
  let spring = glide;
  let frame = 0;
  let timer = 0;
  let last = 0;
  let playing = true;
  let held = false;

  const wait = () => {
    window.clearTimeout(timer);
    if (playing && !held && frame === 0 && !reduced()) {
      timer = window.setTimeout(() => turnTo(Math.round(target) + 1), pace);
    }
  };

  const tick = (now: number) => {
    state = advance(state, target, spring, Math.min(0.064, (now - last) / 1000));
    last = now;
    const rest = state[0] === target && state[1] === 0;
    layout(state[0]);
    frame = rest ? 0 : requestAnimationFrame(tick);
    if (rest) {
      wait();
    }
  };

  function turnTo(to: number, using: Spring = glide, speed?: number) {
    window.clearTimeout(timer);
    target = to;
    spring = using;
    if (speed !== undefined) {
      state = [state[0], Math.max(-maxSpeed, Math.min(maxSpeed, speed))];
    }
    if (reduced()) {
      cancelAnimationFrame(frame);
      frame = 0;
      state = [to, 0];
      layout(to);
      return;
    }
    if (frame === 0) {
      last = performance.now();
      frame = requestAnimationFrame(tick);
    }
  }

  const grab = () => {
    cancelAnimationFrame(frame);
    frame = 0;
    window.clearTimeout(timer);
    state = [state[0], 0];
    return { position: state[0], heading: Math.round(target) };
  };

  return {
    turnTo,
    grab,
    drag: (position) => {
      state = [position, 0];
      target = position;
      layout(position);
    },
    hold: (on) => {
      held = on;
      if (on) {
        window.clearTimeout(timer);
      } else {
        wait();
      }
    },
    play: (on) => {
      playing = on;
      if (on) {
        wait();
      } else {
        window.clearTimeout(timer);
      }
    },
    stop: () => void grab(),
  };
}
