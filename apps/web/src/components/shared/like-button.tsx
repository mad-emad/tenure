"use client";

import { HeartIcon as HeartFilledIcon } from "@solar-icons/react/bold/heart";
import { HeartIcon } from "@solar-icons/react/linear/heart";
import { useState } from "react";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";

/** A figure that steps in from below when it grew and from above when it shrank. */
export function StepCount({ value, className }: { value: number; className?: string }) {
  const [shown, setShown] = useState(value);
  const [step, setStep] = useState<"up" | "down" | null>(null);
  // The direction is worked out when the figure changes, during render (no effect needed).
  if (shown !== value) {
    setStep(value > shown ? "up" : "down");
    setShown(value);
  }
  return (
    <span className={cn("inline-flex overflow-hidden tabular-nums", className)}>
      <span
        key={value}
        className={cn(
          "inline-block",
          step === "up" && "motion-safe:animate-step-up",
          step === "down" && "motion-safe:animate-step-down",
        )}
      >
        {value}
      </span>
    </span>
  );
}

// The like of a post or a comment (ANN-13): a heart that fills when pressed, with its count
// beside it and no word, as people know it from every feed. The heart and the count are one
// button, so a press anywhere on them likes and nothing else: who liked it is shown by the caller
// in words of its own. The press is answered at once: the heart springs and a ring leaves it, and
// the count steps up. It has the measures of the comments button beside it (`gap-1.5 px-2.5`).
export function LikeButton({
  liked,
  count,
  onToggle,
}: {
  liked: boolean;
  count: number;
  onToggle: () => void;
}) {
  // Counts the viewer's own presses, so the heart springs for a press and never for a refetch.
  const [presses, setPresses] = useState(0);
  const sprung = liked && presses > 0;
  const noun = count === 1 ? "like" : "likes";
  return (
    <Button
      variant="ghost"
      className="gap-1.5 px-2.5 text-muted-foreground"
      aria-pressed={liked}
      aria-label={count === 0 ? "Like" : `Like, ${String(count)} ${noun}`}
      onClick={() => {
        setPresses((n) => n + 1);
        onToggle();
      }}
    >
      <span
        key={presses}
        className={cn(
          "relative grid place-items-center",
          sprung && "motion-safe:animate-heart-pop",
        )}
      >
        {liked ? (
          <HeartFilledIcon aria-hidden className="size-5 text-tag-red" />
        ) : (
          <HeartIcon aria-hidden className="size-5 text-foreground" />
        )}
        {sprung ? (
          <span
            aria-hidden
            className="absolute inset-0 rounded-full border border-tag-red opacity-0 motion-safe:animate-heart-ring"
          />
        ) : null}
      </span>
      {count === 0 ? null : <StepCount value={count} />}
    </Button>
  );
}
