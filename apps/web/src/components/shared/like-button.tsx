"use client";

import { HeartIcon as HeartFilledIcon } from "@solar-icons/react/bold/heart";
import { HeartIcon } from "@solar-icons/react/linear/heart";
import { useState } from "react";
import { focusRing } from "@/components/ui/focus";
import { IconButton } from "@/components/ui/icon-button";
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
// beside it and no word, as people know it from every feed. The press is answered at once: the
// heart springs and a ring leaves it, and the count steps up. The count opens who liked it when
// the caller can show them. The count starts 6 px after the heart and the group ends 10 px after
// the count, the same measures as the comments button beside it (`gap-1.5 px-2.5`).
export function LikeButton({
  liked,
  count,
  onToggle,
  onShowLikes,
}: {
  liked: boolean;
  count: number;
  onToggle: () => void;
  /** Opens the list of people who liked it; without it the count is plain text. */
  onShowLikes?: () => void;
}) {
  // Counts the viewer's own presses, so the heart springs for a press and never for a refetch.
  const [presses, setPresses] = useState(0);
  const sprung = liked && presses > 0;
  return (
    <span className="inline-flex items-center">
      <IconButton
        label="Like"
        aria-pressed={liked}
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
            <HeartIcon aria-hidden className="size-5" />
          )}
          {sprung ? (
            <span
              aria-hidden
              className="absolute inset-0 rounded-full border border-tag-red opacity-0 motion-safe:animate-heart-ring"
            />
          ) : null}
        </span>
      </IconButton>
      {count === 0 ? null : onShowLikes === undefined ? (
        <StepCount value={count} className="-ms-1 pe-2.5 text-sm text-muted-foreground" />
      ) : (
        <button
          type="button"
          aria-label={`${String(count)} ${count === 1 ? "like" : "likes"}. Show who liked it`}
          className={cn(
            focusRing,
            "relative -ms-2 me-1.5 rounded-sm px-1 text-sm text-muted-foreground transition-colors duration-150 ease-out after:absolute after:inset-x-0 after:-inset-y-3 hover:text-foreground",
          )}
          onClick={onShowLikes}
        >
          <StepCount value={count} />
        </button>
      )}
    </span>
  );
}
