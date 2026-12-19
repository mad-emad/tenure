"use client";

import { type ReactNode, useRef, useState } from "react";
import { cn } from "@/lib/utils";
import { Face } from "../face";
import { useScrollProgress } from "../motion-hooks";
import { stepOf } from "../scroll-math";
import styles from "./journey.module.css";

export type Seat = { key: string; number: number; name: string; title: string; areas: string };

/**
 * The wide-screen form of the journey: the section holds still while the page scrolls through
 * it, and the window moves from one person's screen to the next. The three people are also
 * buttons, which scroll to their part. Scrolling stays the browser's own.
 */
export function JourneyPin({
  intro,
  seats,
  scenes,
  stack,
}: {
  intro: ReactNode;
  seats: readonly Seat[];
  /** One scene per seat, in the same order: the window and its caption. */
  scenes: readonly ReactNode[];
  /** The same story as a plain list, shown where the section does not hold still. */
  stack: ReactNode;
}) {
  const ref = useRef<HTMLDivElement>(null);
  const [step, setStep] = useState(0);
  useScrollProgress(ref, "pinned", (progress) => {
    setStep(stepOf(progress, seats.length));
  });

  const go = (index: number) => {
    const element = ref.current;
    if (element === null) return;
    const box = element.getBoundingClientRect();
    const span = box.height - window.innerHeight;
    const top = window.scrollY + box.top + span * ((index + 0.5) / seats.length);
    window.scrollTo({ top, behavior: "smooth" });
  };

  return (
    <div ref={ref} className={styles.track}>
      <div className={styles.pin}>
        <div className={styles.frame}>
          <div className={styles.intro}>{intro}</div>
          <ol className={styles.rail} aria-label="Who sees the request">
            {seats.map((seat, index) => (
              <li key={seat.key}>
                <button
                  type="button"
                  className={styles.seat}
                  aria-pressed={index === step}
                  onClick={() => {
                    go(index);
                  }}
                >
                  <Face number={seat.number} className={styles.face} />
                  <span className={styles.who}>
                    <span className={styles.name}>{seat.name}</span>
                    <span className={styles.role}>{seat.title}</span>
                    <span className={styles.role}>{seat.areas}</span>
                  </span>
                </button>
              </li>
            ))}
          </ol>
          <div className={styles.stage}>
            {seats.map((seat, index) => (
              <div key={seat.key} className={cn(styles.scene, index === step && styles.sceneOn)}>
                {scenes[index]}
              </div>
            ))}
          </div>
          {stack}
        </div>
      </div>
    </div>
  );
}
