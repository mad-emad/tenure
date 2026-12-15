// The pointer on the deck of feature cards (feature-deck.tsx): which card it is over, a soft glare
// that follows it across that card, and dragging the deck sideways with a mouse, pen or finger,
// which can start again at once, even while the deck is still settling from the last drag.
// A press becomes a drag only once it has moved a few pixels, so a tap stays a tap.

export type DeckPointer = {
  /** The pointer came onto the cards (true) or left them (false). */
  hover: (over: boolean) => void;
  start: () => void;
  /** `dx` is how far the pointer has moved since the press, in pixels. */
  move: (dx: number) => void;
  /** `velocity` is the pointer's speed at release, in pixels per millisecond. */
  end: (dx: number, velocity: number) => void;
};

type Press = {
  id: number;
  x: number;
  lastX: number;
  lastTime: number;
  velocity: number;
  moved: boolean;
};

const slop = 4;

/**
 * Where a dragged deck comes to rest, counted from the card it was heading for when it was caught
 * (`heading`), so a drag that catches it before it has settled moves on from there. `dragged` is
 * how far the drag itself moved it, in cards: a flick (`speed`, in cards per millisecond, past a
 * third of a card's width in 0.8 of a second) or a drag of more than a quarter of a card moves
 * exactly one card; a drag of more than one and a half cards rests on the nearest card to where
 * it was let go (`heading + dragged`, rounded); anything shorter goes on to `heading`.
 */
export function settle(heading: number, dragged: number, speed: number): number {
  if (Math.abs(dragged) > 1.5) {
    return Math.round(heading + dragged);
  }
  if (Math.abs(speed) > 0.0012) {
    return heading + Math.sign(speed);
  }
  return Math.abs(dragged) > 0.25 ? heading + Math.sign(dragged) : heading;
}

/** The card an event happened on, if any. */
function cardOf(target: EventTarget | null): HTMLElement | null {
  return target instanceof Element ? target.closest<HTMLElement>(".deck-card") : null;
}

// Keeps the pointer's latest speed, for a flick at release.
function track(press: Press, event: PointerEvent): void {
  const now = performance.now();
  if (now > press.lastTime) {
    press.velocity = (event.clientX - press.lastX) / (now - press.lastTime);
  }
  press.lastX = event.clientX;
  press.lastTime = now;
}

function glare(card: HTMLElement, event: PointerEvent): void {
  const rect = card.getBoundingClientRect();
  const x = ((event.clientX - rect.left) / Math.max(1, rect.width)) * 100;
  const y = ((event.clientY - rect.top) / Math.max(1, rect.height)) * 100;
  card.style.setProperty("--glare-x", `${x.toFixed(1)}%`);
  card.style.setProperty("--glare-y", `${y.toFixed(1)}%`);
  card.style.setProperty("--glare", event.pointerType === "touch" ? "0" : "1");
}

/** Listens on `deck` until the returned function is called. */
export function listenDeck(deck: HTMLElement, handlers: DeckPointer): () => void {
  let lit: HTMLElement | null = null;
  let press: Press | null = null;

  const light = (card: HTMLElement | null) => {
    if (lit === card) {
      return;
    }
    lit?.style.setProperty("--glare", "0");
    lit = card;
    handlers.hover(card !== null);
  };

  const onMove = (event: PointerEvent) => {
    if (press?.id !== event.pointerId) {
      const card = cardOf(event.target);
      light(card);
      if (card !== null) {
        glare(card, event);
      }
      return;
    }
    track(press, event);
    const dx = event.clientX - press.x;
    if (!press.moved && Math.abs(dx) > slop) {
      press.moved = true;
      deck.dataset.dragging = "";
      handlers.start();
    }
    if (press.moved) {
      handlers.move(dx);
    }
  };

  const onDown = (event: PointerEvent) => {
    // A press anywhere on the deck catches it, not only on a card: while the deck settles, the
    // next card has not yet reached the spot where the pointer comes down.
    if (event.button !== 0) {
      return;
    }
    const now = performance.now();
    press = {
      id: event.pointerId,
      x: event.clientX,
      lastX: event.clientX,
      lastTime: now,
      velocity: 0,
      moved: false,
    };
    deck.setPointerCapture(event.pointerId);
  };

  const onUp = (event: PointerEvent) => {
    if (press?.id !== event.pointerId) {
      return;
    }
    if (press.moved) {
      // A pointer that stopped before it let go throws nothing.
      const still = performance.now() - press.lastTime > 80;
      handlers.end(event.clientX - press.x, still ? 0 : press.velocity);
    }
    press = null;
    delete deck.dataset.dragging;
  };

  const onLeave = () => {
    if (press === null) {
      light(null);
    }
  };

  const events = [
    ["pointermove", onMove],
    ["pointerdown", onDown],
    ["pointerup", onUp],
    ["pointercancel", onUp],
    ["pointerleave", onLeave],
  ] as const;
  for (const [name, handler] of events) {
    deck.addEventListener(name, handler);
  }
  return () => {
    for (const [name, handler] of events) {
      deck.removeEventListener(name, handler);
    }
  };
}
