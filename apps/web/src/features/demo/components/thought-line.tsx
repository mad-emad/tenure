"use client";

import { CheckIcon } from "@solar-icons/react/linear/check";
import { Star2Icon } from "@solar-icons/react/linear/star-2";
import { useLayoutEffect, useRef } from "react";

// Tenths of a second as the timer shows them: "3.2s", then "1m 4.0s".
const format = (tenths: number) =>
  tenths < 600
    ? `${(tenths / 10).toFixed(1)}s`
    : `${String(Math.floor(tenths / 600))}m ${((tenths % 600) / 10).toFixed(1)}s`;

/**
 * React Bits' Thought Line, adapted (stage.css): a turning, breathing star, a shimmering label
 * that settles into its done label, a running timer, and the steps under it, each arriving below
 * the last, the one in work pulsing and the finished ones ticked. Every step is laid out from the
 * start and the ones not reached are hidden, so the line never grows and nothing around it moves.
 * `done` steps are finished; while `working`, the next one is in work.
 */
export function ThoughtLine({
  label,
  doneLabel,
  steps,
  done,
  working,
}: {
  label: string;
  doneLabel: string;
  steps: readonly string[];
  done: number;
  working: boolean;
}) {
  const timer = useRef<HTMLSpanElement>(null);
  const stack = useRef<HTMLSpanElement>(null);
  const workText = useRef<HTMLSpanElement>(null);
  const doneText = useRef<HTMLSpanElement>(null);
  const started = useRef<number | null>(null);

  // The timer is painted straight into the DOM ten times a second, so the list never re-renders
  // for it.
  useLayoutEffect(() => {
    if (!working) {
      return undefined;
    }
    started.current ??= performance.now();
    const paint = () => {
      if (timer.current !== null) {
        timer.current.textContent = format(
          Math.floor((performance.now() - (started.current ?? 0)) / 100),
        );
      }
    };
    paint();
    const id = setInterval(paint, 100);
    return () => clearInterval(id);
  }, [working]);

  // The two labels share one cell as wide as the longer; the timer slides to the end of the one
  // showing.
  useLayoutEffect(() => {
    const active = working ? workText.current : doneText.current;
    if (active === null || stack.current === null || timer.current === null) {
      return;
    }
    const shift = active.offsetWidth - stack.current.offsetWidth;
    const direction = getComputedStyle(stack.current).direction === "rtl" ? -1 : 1;
    timer.current.style.transform = `translateX(${String(shift * direction)}px)`;
  }, [working]);

  return (
    <div aria-hidden className="thought" data-working={working ? "" : undefined}>
      <div className="thought-head">
        <span className="thought-glyph">
          <Star2Icon />
        </span>
        <span ref={stack} className="thought-label">
          <span ref={workText} className="thought-text" data-active={working ? "" : undefined}>
            <span className="thought-breath">{label}</span>
          </span>
          <span
            ref={doneText}
            className="thought-text thought-text-done"
            data-active={working ? undefined : ""}
          >
            {doneLabel}
          </span>
        </span>
        <span ref={timer} className="thought-timer" data-done={working ? undefined : ""}>
          0.0s
        </span>
      </div>
      <ThoughtSteps steps={steps} done={done} working={working} />
    </div>
  );
}

// The steps, each finished, in work or not reached yet (hidden, but holding its place).
function ThoughtSteps({
  steps,
  done,
  working,
}: {
  steps: readonly string[];
  done: number;
  working: boolean;
}) {
  return (
    <div className="thought-steps">
      {steps.map((step, index) => {
        const state = !working || index < done ? "done" : index === done ? "work" : "ahead";
        return (
          <div key={step} className="thought-step" data-state={state}>
            <span className="thought-mark">
              {state === "work" ? <i className="thought-pulse" /> : <CheckIcon />}
            </span>
            <span className="thought-step-text">{step}</span>
          </div>
        );
      })}
    </div>
  );
}
