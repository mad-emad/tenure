"use client";

import { CheckCircleIcon } from "@solar-icons/react/linear/check-circle";
import { LoaderIcon } from "@solar-icons/react/linear/loader";
import { RecordCircleIcon } from "@solar-icons/react/linear/record-circle";
import { RestartIcon } from "@solar-icons/react/linear/restart";
import { useEffect, useState } from "react";
import { Wordmark } from "@/components/shared/wordmark";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";
import { checklistLines, nextTick } from "../checklist";
import { useStageRise } from "./demo-stage";
import { Arrive } from "./stage-parts";

type LineState = "done" | "working" | "waiting";

function LineIcon({ state }: { state: LineState }) {
  if (state === "done") {
    return <CheckCircleIcon aria-hidden className="size-4 text-success-foreground" />;
  }
  if (state === "working") {
    return <LoaderIcon aria-hidden className="size-4 motion-safe:animate-spin" />;
  }
  return <RecordCircleIcon aria-hidden className="size-4 text-muted-foreground" />;
}

const ringRadius = 26;
const ringLength = 2 * Math.PI * ringRadius;

// The logo's mark inside a ring that closes as the lines finish. Decorative: the count beside
// the heading and the live region say the same.
function ProgressMark({ share }: { share: number }) {
  return (
    <span aria-hidden className="relative flex size-14 shrink-0 items-center justify-center">
      <svg viewBox="0 0 56 56" className="absolute inset-0 size-full -rotate-90">
        <circle
          cx="28"
          cy="28"
          r={ringRadius}
          fill="none"
          strokeWidth="2"
          className="stroke-border"
        />
        <circle
          cx="28"
          cy="28"
          r={ringRadius}
          fill="none"
          strokeWidth="2"
          strokeLinecap="round"
          strokeDasharray={ringLength}
          strokeDashoffset={ringLength * (1 - share)}
          className="stroke-foreground motion-safe:transition-[stroke-dashoffset] motion-safe:duration-500 motion-safe:ease-out"
        />
      </svg>
      <Wordmark mark className="size-6" />
    </span>
  );
}

// The nine lines (09-demo.md §2.2): done lines ticked, the one in work spinning, the rest quiet.
function Checklist({ done }: { done: number }) {
  return (
    <ol className="demo-stage-card flex flex-col gap-3 p-5 text-sm">
      {checklistLines.map((line, index) => {
        const state: LineState = index < done ? "done" : index === done ? "working" : "waiting";
        return (
          <li
            key={line}
            className={cn(
              "flex items-start gap-3 transition-colors duration-300 ease-out",
              state === "waiting" && "text-muted-foreground",
              state === "working" && "font-medium",
            )}
          >
            <span className="mt-0.5">
              <LineIcon state={state} />
            </span>
            <span>{line}</span>
          </li>
        );
      })}
    </ol>
  );
}

// The provisioning screen (09-demo.md §2.2): the checklist ticks on a client timer while the one
// request runs (DEMO-06); each finished line is announced once in a polite live region (DEMO-07).
// The stage's sun climbs with the lines, and nothing moves under reduced motion.
export function ProvisioningScreen({
  answered,
  slow,
  stalled,
  lifetimeHours,
  onRetry,
  onDone,
}: {
  answered: boolean;
  slow: boolean;
  stalled: boolean;
  lifetimeHours: number;
  onRetry: () => void;
  onDone: () => void;
}) {
  const [done, setDone] = useState(0);
  const total = checklistLines.length;
  useStageRise(done / total);

  useEffect(() => {
    const delay = nextTick(done, answered);
    if (delay === null && answered) {
      onDone();
    }
    const id = delay === null ? undefined : setTimeout(() => setDone((count) => count + 1), delay);
    return () => clearTimeout(id);
  }, [done, answered, onDone]);

  const lastDone = done > 0 ? checklistLines[done - 1] : undefined;
  return (
    <section className="flex flex-col gap-6" aria-labelledby="provisioning-title">
      <Arrive order={0} className="flex items-center gap-4">
        <ProgressMark share={done / total} />
        <div className="flex min-w-0 flex-col gap-1">
          <h1 id="provisioning-title">Setting up a private workspace for you</h1>
        </div>
      </Arrive>
      <Arrive order={1}>
        <Checklist done={done} />
      </Arrive>
      <p className="sr-only" aria-live="polite">
        {lastDone === undefined ? "" : `Done: ${lastDone}`}
      </p>
      <Arrive order={2} className="flex flex-wrap items-baseline justify-between gap-x-4 gap-y-1">
        <p className="text-sm text-muted-foreground">
          This workspace is yours alone. No sign-up. It is deleted after {lifetimeHours} hours.
        </p>
        <p aria-hidden className="text-sm font-medium tabular-nums">
          {done} of {total}
        </p>
      </Arrive>
      {slow && !stalled ? (
        <p className="text-sm" aria-live="polite">
          Still working — this can take a few more seconds.
        </p>
      ) : null}
      {stalled ? (
        <div className="flex flex-col items-start gap-3" role="alert">
          <p className="text-sm">This is taking longer than it should.</p>
          <Button onClick={onRetry}>
            <RestartIcon aria-hidden />
            Try again
          </Button>
        </div>
      ) : null}
    </section>
  );
}
