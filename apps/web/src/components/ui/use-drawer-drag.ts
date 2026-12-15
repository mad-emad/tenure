"use client";

import {
  type PointerEvent as ReactPointerEvent,
  type RefObject,
  useCallback,
  useRef,
  useState,
} from "react";
import {
  backdropOpacity,
  type DragSample,
  drawerOffset,
  drawerRelease,
  releaseVelocity,
} from "./drawer-release";

// Drag to dismiss for every bottom drawer (UI-60): the phone's dialogs and `Sheet side="bottom"`
// share this one hook. While the finger is down the drawer is the finger: its `transform` is
// written straight onto the element, with no transition and no React render per move. On release
// it either closes or springs back on the drawer curve. Closing goes through Radix, by the same
// Escape the keyboard sends, so `onOpenChange`, a consumer's refusal (a form still sending) and
// the return of focus all behave as they do for any other close.

/** Movement before a press becomes a drag, so a tap on a button inside stays a tap. */
const slop = 8;
/** Drawer timings of UI-18: sheets settle on the drawer curve in 300 ms and leave in 200 ms. */
const settleMs = 300;
const leaveMs = 200;
/** Where a drag never starts: text being edited, and the scroll area's own bar. */
const noDrag = "input, textarea, select, [contenteditable], [data-drawer-no-drag]";

type Drag = {
  pointerId: number;
  startX: number;
  startY: number;
  /** Where the drawer was when it was caught, so a drawer caught mid-spring does not jump. */
  base: number;
  offset: number;
  height: number;
  fromHandle: boolean;
  active: boolean;
  samples: DragSample[];
};

type Context = {
  content: RefObject<HTMLDivElement | null>;
  overlay: RefObject<HTMLDivElement | null>;
  drag: { current: Drag | null };
  timer: { current: number | undefined };
};

function reducedMotion(): boolean {
  return window.matchMedia("(prefers-reduced-motion: reduce)").matches;
}

// A press inside a list that has been scrolled belongs to the list: the drawer only follows when
// every scroller between the finger and the drawer is at its top.
function insideScrolled(target: Element, root: Element): boolean {
  for (
    let node: Element | null = target;
    node !== null && node !== root;
    node = node.parentElement
  ) {
    if (node.scrollTop > 0 && node.scrollHeight > node.clientHeight) {
      return true;
    }
  }
  return false;
}

// The drawer's offset right now, read from the computed matrix so a spring in flight can be caught.
function currentOffset(element: HTMLElement): number {
  const transform = getComputedStyle(element).transform;
  return transform === "none" ? 0 : new DOMMatrixReadOnly(transform).m42;
}

function place(context: Context, offset: number, height: number) {
  const content = context.content.current;
  const overlay = context.overlay.current;
  if (content !== null) {
    content.style.transform = `translate3d(0, ${String(offset)}px, 0)`;
  }
  if (overlay !== null) {
    overlay.style.opacity = String(backdropOpacity(offset, height));
  }
}

// Reading a computed style makes the browser settle the styles set so far.
function flushStyles(element: HTMLElement | null): string | undefined {
  return element === null ? undefined : getComputedStyle(element).transform;
}

// One timing for the drawer and its backdrop, so they always move as one. Before a transition
// starts, the styles are read once, so it starts from where the finger left the drawer even when
// no frame was drawn since the last move.
function timing(context: Context, ms: number) {
  if (ms > 0) {
    flushStyles(context.content.current);
    flushStyles(context.overlay.current);
  }
  const value = (property: string) =>
    ms === 0 ? "none" : `${property} ${String(ms)}ms var(--ease-drawer)`;
  context.content.current?.style.setProperty("transition", value("transform"));
  context.overlay.current?.style.setProperty("transition", value("opacity"));
}

function clear(element: HTMLElement | null, properties: string[]) {
  for (const property of properties) {
    element?.style.removeProperty(property);
  }
}

function later(context: Context, ms: number, run: () => void) {
  window.clearTimeout(context.timer.current);
  context.timer.current = window.setTimeout(run, ms);
}

function settle(context: Context) {
  const ms = reducedMotion() ? 0 : settleMs;
  timing(context, ms);
  place(context, 0, 1);
  later(context, ms, () => {
    clear(context.content.current, ["transform", "transition", "user-select"]);
    clear(context.overlay.current, ["opacity", "transition"]);
  });
}

function dismiss(context: Context) {
  const content = context.content.current;
  const overlay = context.overlay.current;
  if (content === null) {
    return;
  }
  const ms = reducedMotion() ? 0 : leaveMs;
  timing(context, ms);
  // Past its own height and the 8 px it floats above the screen's edge.
  content.style.transform = "translate3d(0, calc(100% + 0.5rem), 0)";
  content.style.pointerEvents = "none";
  overlay?.style.setProperty("opacity", "0");
  later(context, ms, () => {
    // It has already left, so Radix's exit animation is skipped and it unmounts at once.
    content.style.animation = "none";
    overlay?.style.setProperty("animation", "none");
    content.dispatchEvent(new KeyboardEvent("keydown", { key: "Escape", bubbles: true }));
    // A dialog that refuses to close (a form still sending) comes back up.
    later(context, 100, () => {
      if (content.isConnected && content.dataset.state === "open") {
        clear(content, ["animation", "pointer-events"]);
        clear(overlay, ["animation"]);
        settle(context);
      }
    });
  });
}

// Before the slop is passed the press may still be a tap, a scroll or a sideways swipe; once a
// vertical pull wins, the drawer takes the pointer.
function activate(context: Context, drag: Drag, event: PointerEvent): boolean {
  const dx = event.clientX - drag.startX;
  const dy = event.clientY - drag.startY;
  if (Math.abs(dx) < slop && Math.abs(dy) < slop) {
    return false;
  }
  if (Math.abs(dx) > Math.abs(dy) || (!drag.fromHandle && dy < 0)) {
    stop(context);
    return false;
  }
  const content = context.content.current;
  drag.active = true;
  drag.startY = event.clientY;
  try {
    content?.setPointerCapture(event.pointerId);
  } catch {
    // The pointer is already gone (lifted between events); the release that follows ends the drag.
  }
  content?.style.setProperty("user-select", "none");
  window.getSelection()?.removeAllRanges();
  return true;
}

function track(context: Context, event: PointerEvent) {
  const drag = context.drag.current;
  if (drag === null || event.pointerId !== drag.pointerId) {
    return;
  }
  if (!drag.active && !activate(context, drag, event)) {
    return;
  }
  drag.offset = drawerOffset(drag.base + event.clientY - drag.startY);
  drag.samples.push({ time: event.timeStamp, y: event.clientY });
  if (drag.samples.length > 20) {
    drag.samples.shift();
  }
  place(context, drag.offset, drag.height);
}

function stopClick(event: Event) {
  event.stopPropagation();
}

function release(context: Context, event: PointerEvent) {
  const drag = context.drag.current;
  const content = context.content.current;
  if (drag === null || content === null || event.pointerId !== drag.pointerId) {
    return;
  }
  stop(context);
  if (!drag.active) {
    if (drag.base !== 0) {
      settle(context);
    }
    return;
  }
  // A drag is not a click on whatever it started on.
  content.addEventListener("click", stopClick, { capture: true, once: true });
  window.setTimeout(() => content.removeEventListener("click", stopClick, true), 0);
  drag.samples.push({ time: event.timeStamp, y: event.clientY });
  const decision =
    event.type === "pointercancel"
      ? "settle"
      : drawerRelease({
          offset: drag.offset,
          height: drag.height,
          velocity: releaseVelocity(drag.samples),
        });
  if (decision === "dismiss") {
    dismiss(context);
  } else {
    settle(context);
  }
}

const listeners = new WeakMap<
  Context,
  { move: (e: PointerEvent) => void; up: (e: PointerEvent) => void }
>();

function listen(context: Context) {
  const handlers = {
    move: (e: PointerEvent) => track(context, e),
    up: (e: PointerEvent) => release(context, e),
  };
  listeners.set(context, handlers);
  document.addEventListener("pointermove", handlers.move);
  document.addEventListener("pointerup", handlers.up);
  document.addEventListener("pointercancel", handlers.up);
}

function stop(context: Context) {
  const handlers = listeners.get(context);
  if (handlers !== undefined) {
    document.removeEventListener("pointermove", handlers.move);
    document.removeEventListener("pointerup", handlers.up);
    document.removeEventListener("pointercancel", handlers.up);
    listeners.delete(context);
  }
  context.drag.current = null;
}

function grab(context: Context, event: ReactPointerEvent<HTMLDivElement>) {
  const content = context.content.current;
  const target = event.target;
  if (content === null || !(target instanceof Element) || target.closest(noDrag) !== null) {
    return;
  }
  const fromHandle = target.closest("[data-drawer-handle]") !== null;
  if (!fromHandle && insideScrolled(target, content)) {
    return;
  }
  window.clearTimeout(context.timer.current);
  const base = currentOffset(content);
  const height = content.offsetHeight;
  timing(context, 0);
  place(context, base, height);
  context.drag.current = {
    pointerId: event.pointerId,
    startX: event.clientX,
    startY: event.clientY,
    base,
    offset: base,
    height,
    fromHandle,
    active: false,
    samples: [{ time: event.timeStamp, y: event.clientY }],
  };
  listen(context);
}

// Touch scrolling is decided by the browser on the first move; once the drawer has the finger, or
// a downward pull starts at the top, neither the page nor the list may scroll under it.
function holdTouch(context: Context, event: TouchEvent) {
  const drag = context.drag.current;
  const touch = event.touches[0];
  if (drag === null || touch === undefined) {
    return;
  }
  if (drag.active || drag.fromHandle || touch.clientY > drag.startY) {
    event.preventDefault();
  }
}

/**
 * Wires a drawer for dragging. `isDrawer` is asked at each press: a dialog is a drawer only below
 * `sm`. Give the content `contentRef` and `onPointerDown`, and its backdrop `overlayRef`.
 */
export function useDrawerDrag(isDrawer: () => boolean) {
  const content = useRef<HTMLDivElement>(null);
  const overlay = useRef<HTMLDivElement>(null);
  const drag = useRef<Drag | null>(null);
  const timer = useRef<number | undefined>(undefined);
  const [context] = useState<Context>(() => ({ content, overlay, drag, timer }));

  // The content mounts inside a portal after this component, so it is wired when it appears.
  const contentRef = useCallback(
    (element: HTMLDivElement | null) => {
      content.current = element;
      if (element === null) {
        return undefined;
      }
      const onTouchMove = (event: TouchEvent) => holdTouch(context, event);
      element.addEventListener("touchmove", onTouchMove, { passive: false });
      return () => {
        element.removeEventListener("touchmove", onTouchMove);
        window.clearTimeout(context.timer.current);
        stop(context);
        content.current = null;
      };
    },
    [context],
  );

  const onPointerDown = (event: ReactPointerEvent<HTMLDivElement>) => {
    if (drag.current === null && event.button === 0 && isDrawer()) {
      grab(context, event);
    }
  };

  return { contentRef, overlayRef: overlay, onPointerDown };
}
