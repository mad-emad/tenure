"use client";

import { RestartIcon } from "@solar-icons/react/linear/restart";
import { useEffect, useState } from "react";
import { Button } from "@/components/ui/button";
import { checklistLines, nextTick } from "../checklist";
import { useStageProgress } from "./stage-progress";
import { ThoughtLine } from "./thought-line";

// The provisioning screen (09-demo.md §2.2): the checklist ticks on a client timer while the one
// request runs (DEMO-06); each finished line is announced once in a polite live region (DEMO-07).
// The whole checklist is laid out from the start and a line is kept for the "still working" note,
// so the centred screen never grows while the lines arrive; the stage's wordmark fills as they
// finish.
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
  useStageProgress(done / checklistLines.length);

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
    <section
      aria-labelledby="provisioning-title"
      className="daybreak-form flex min-w-0 flex-col motion-safe:animate-in motion-safe:duration-500 motion-safe:ease-out motion-safe:fade-in-0"
    >
      <h1 id="provisioning-title" className="text-balance">
        Setting up your workspace
      </h1>
      <ThoughtLine
        label="Generating…"
        doneLabel="Generated in"
        steps={checklistLines}
        done={done}
        working={done < checklistLines.length}
      />
      <p className="sr-only" aria-live="polite">
        {lastDone === undefined ? "" : `Done: ${lastDone}`}
      </p>
      {stalled ? (
        <>
          <p className="min-h-5 text-sm text-muted-foreground" role="alert">
            This is taking longer than it should.
          </p>
          <Button className="stage-action" onClick={onRetry}>
            <RestartIcon aria-hidden />
            Try again
          </Button>
        </>
      ) : (
        <p className="min-h-5 text-sm text-muted-foreground" aria-live="polite">
          {slow ? "Still working, this can take a few more seconds." : ""}
        </p>
      )}
    </section>
  );
}
