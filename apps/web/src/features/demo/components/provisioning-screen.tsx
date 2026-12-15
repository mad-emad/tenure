"use client";

import { CheckCircleIcon as CheckIcon } from "@solar-icons/react/linear/check-circle";
import { LoaderIcon as LoaderCircleIcon } from "@solar-icons/react/linear/loader";
import { RecordCircleIcon as CircleIcon } from "@solar-icons/react/linear/record-circle";
import { useEffect, useState } from "react";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";
import { checklistLines, nextTick } from "../checklist";

type LineState = "done" | "working" | "waiting";

function LineIcon({ state }: { state: LineState }) {
  if (state === "done") {
    return <CheckIcon aria-hidden className="size-4 text-success-foreground" />;
  }
  if (state === "working") {
    return (
      <LoaderCircleIcon
        aria-hidden
        className="size-4 text-muted-foreground motion-safe:animate-spin"
      />
    );
  }
  return <CircleIcon aria-hidden className="size-4 text-muted-foreground" />;
}

// The provisioning screen (09-demo.md §2.2): the checklist ticks on a client timer while the one
// request runs (DEMO-06); each finished line is announced once in a polite live region (DEMO-07).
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
    <section className="flex w-full max-w-lg flex-col gap-6" aria-labelledby="provisioning-title">
      <h1 id="provisioning-title" className="text-center text-xl font-semibold text-balance">
        Setting up a private workspace for you
      </h1>
      <ol className="flex flex-col gap-3 rounded-xl bg-card p-5 text-sm">
        {checklistLines.map((line, index) => {
          const state: LineState = index < done ? "done" : index === done ? "working" : "waiting";
          return (
            <li key={line} className="flex items-start gap-3">
              <span className="mt-0.5">
                <LineIcon state={state} />
              </span>
              <span className={cn(state === "waiting" && "text-muted-foreground")}>{line}</span>
            </li>
          );
        })}
      </ol>
      <p className="sr-only" aria-live="polite">
        {lastDone === undefined ? "" : `Done: ${lastDone}`}
      </p>
      <p className="text-center text-sm text-muted-foreground">
        This workspace is yours alone. No sign-up. It is deleted after {lifetimeHours} hours.
      </p>
      {slow && !stalled ? (
        <p className="text-center text-sm" aria-live="polite">
          Still working — this can take a few more seconds.
        </p>
      ) : null}
      {stalled ? (
        <div className="flex flex-col items-center gap-3" role="alert">
          <p className="text-sm">This is taking longer than it should.</p>
          <Button onClick={onRetry}>Try again</Button>
        </div>
      ) : null}
    </section>
  );
}
