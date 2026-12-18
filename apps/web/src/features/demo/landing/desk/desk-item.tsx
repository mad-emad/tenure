"use client";

import { type ReactNode, useEffect, useRef } from "react";

// The pile's order: whatever was touched last lies on top.
const pile = { top: 10 };

/** A thing on the desk. A mouse or pen can pick it up and move it; a touch brings it to the top. */
export function DeskItem({ className, children }: { className: string; children: ReactNode }) {
  const ref = useRef<HTMLDivElement>(null);

  useEffect(() => {
    const item = ref.current;
    if (item === null) {
      return undefined;
    }
    const moved = { x: 0, y: 0 };
    let grip: { x: number; y: number } | null = null;
    const down = (event: PointerEvent) => {
      pile.top += 1;
      item.style.zIndex = String(pile.top);
      if (event.pointerType === "touch") {
        return;
      }
      grip = { x: event.clientX - moved.x, y: event.clientY - moved.y };
      item.setPointerCapture(event.pointerId);
      item.setAttribute("data-held", "");
    };
    const move = (event: PointerEvent) => {
      if (grip === null) {
        return;
      }
      moved.x = event.clientX - grip.x;
      moved.y = event.clientY - grip.y;
      item.style.translate = `${String(moved.x)}px ${String(moved.y)}px`;
    };
    const up = () => {
      grip = null;
      item.removeAttribute("data-held");
    };
    item.addEventListener("pointerdown", down);
    item.addEventListener("pointermove", move);
    item.addEventListener("pointerup", up);
    item.addEventListener("pointercancel", up);
    return () => {
      item.removeEventListener("pointerdown", down);
      item.removeEventListener("pointermove", move);
      item.removeEventListener("pointerup", up);
      item.removeEventListener("pointercancel", up);
    };
  }, []);

  return (
    <div ref={ref} className={className}>
      {children}
    </div>
  );
}
