"use client";

import { RestartIcon } from "@solar-icons/react/linear/restart";
import { useEffect, useState } from "react";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";
import { checklistLines, nextTick } from "../checklist";
import { StageText } from "./stage-parts";

// The nine lines (09-demo.md §2.2) as a bar in nine parts and the line in work.
function Checklist({ done }: { done: number }) {
  return (
    <div className="flex flex-col gap-3">
      <div aria-hidden className="flex gap-1">
        {checklistLines.map((line, index) => (
          <span
            key={line}
            className={cn(
              "h-1 flex-1 rounded-full bg-primary transition-opacity duration-200 ease-out",
              index >= done && "opacity-15",
            )}
          />
        ))}
      </div>
      <p aria-hidden className="truncate text-sm text-muted-foreground">
        {checklistLines[Math.min(done, checklistLines.length - 1)]}
      </p>
    </div>
  );
}

// The provisioning screen (09-demo.md §2.2): the checklist ticks on a client timer while the one
// request runs (DEMO-06); each finished line is announced once in a polite live region (DEMO-07).
export function ProvisioningScreen({
  answered,
  slow,
  stalled,
  onRetry,
  onDone,
}: {
  answered: boolean;
  slow: boolean;
  stalled: boolean;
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
    <section aria-labelledby="provisioning-title">
      <StageText
        titleId="provisioning-title"
        title="Setting up your workspace"
        action={
          stalled ? (
            <Button className="stage-action" onClick={onRetry}>
              <RestartIcon aria-hidden />
              Try again
            </Button>
          ) : undefined
        }
      >
        <Checklist done={done} />
        <p className="sr-only" aria-live="polite">
          {lastDone === undefined ? "" : `Done: ${lastDone}`}
        </p>
        {slow && !stalled ? (
          <p className="text-sm" aria-live="polite">
            Still working — this can take a few more seconds.
          </p>
        ) : null}
        {stalled ? (
          <p className="text-sm" role="alert">
            This is taking longer than it should.
          </p>
        ) : null}
      </StageText>
    </section>
  );
}
