"use client";

import { type ReactNode, useEffect, useRef } from "react";
import styles from "./blueprint.module.css";

type Point = { x: number; y: number };

/** Where the glass wanders by itself, as fractions of the drawing. */
function wander(seconds: number): Point {
  return { x: 0.5 + 0.33 * Math.cos(seconds / 2.6), y: 0.48 + 0.3 * Math.sin(seconds / 1.9) };
}

// The drawing twice, one over the other: the plan, and the product as built, seen only through a
// round glass. The glass follows the pointer, and wanders over the plan when nothing points at it.
export function Lens({ plan, built }: { plan: ReactNode; built: ReactNode }) {
  const ref = useRef<HTMLDivElement>(null);

  useEffect(() => {
    const box = ref.current;
    if (box === null) {
      return undefined;
    }
    const still = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    const at: Point = { x: 0.64, y: 0.4 };
    let aim: Point | null = null;
    let frame = 0;
    const place = () => {
      box.style.setProperty("--lens-x", `${(at.x * 100).toFixed(2)}%`);
      box.style.setProperty("--lens-y", `${(at.y * 100).toFixed(2)}%`);
    };
    const step = (time: number) => {
      const goal = aim ?? wander(time / 1000);
      at.x += (goal.x - at.x) * 0.12;
      at.y += (goal.y - at.y) * 0.12;
      place();
      frame = requestAnimationFrame(step);
    };
    const move = (event: PointerEvent) => {
      const bounds = box.getBoundingClientRect();
      aim = {
        x: (event.clientX - bounds.left) / bounds.width,
        y: (event.clientY - bounds.top) / bounds.height,
      };
      if (still) {
        at.x = aim.x;
        at.y = aim.y;
        place();
      }
    };
    const leave = () => {
      aim = null;
    };
    place();
    if (!still) {
      frame = requestAnimationFrame(step);
    }
    box.addEventListener("pointermove", move);
    box.addEventListener("pointerdown", move);
    box.addEventListener("pointerleave", leave);
    box.addEventListener("pointercancel", leave);
    return () => {
      cancelAnimationFrame(frame);
      box.removeEventListener("pointermove", move);
      box.removeEventListener("pointerdown", move);
      box.removeEventListener("pointerleave", leave);
      box.removeEventListener("pointercancel", leave);
    };
  }, []);

  return (
    <div ref={ref} className={styles.drawing}>
      <div className={styles.layer}>{plan}</div>
      <div className={`${styles.layer} ${styles.glass}`}>{built}</div>
      <div className={styles.ring}>
        <span>As built</span>
      </div>
    </div>
  );
}
