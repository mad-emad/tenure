"use client";

import { RestartIcon } from "@solar-icons/react/linear/restart";
import { PlayIcon } from "@solar-icons/react/linear/play";
import { useCallback, useEffect, useRef, useState } from "react";
import { Button } from "@/components/ui/button";
import { useGetDemo } from "@/lib/api/generated/demo/demo";
import { useGetSession } from "@/lib/api/generated/identity/identity";
import { takeStartRequest } from "../demo-storage";
import { type StartState, useDemoStart } from "../hooks/use-demo-start";
import { useEnterAs } from "../hooks/use-enter-as";
import { ProvisioningScreen } from "./provisioning-screen";
import { ReadyScreen } from "./ready-screen";
import { RefusalScreen } from "./refusal-screen";
import { StageText } from "./stage-parts";

function ColdStart({ lifetimeHours, onStart }: { lifetimeHours: number; onStart: () => void }) {
  return (
    <StageText
      title="Try Tenure"
      lead="A private workspace with a made-up company of 56 people."
      action={
        <Button className="stage-action" onClick={onStart}>
          <PlayIcon aria-hidden />
          Start your demo
        </Button>
      }
      note={`No sign-up. Deleted after ${String(lifetimeHours)} hours.`}
    />
  );
}

function Failed({ onRetry }: { onRetry: () => void }) {
  return (
    <section role="alert">
      <StageText
        title="The demo could not be started"
        action={
          <Button className="stage-action" onClick={onRetry}>
            <RestartIcon aria-hidden />
            Try again
          </Button>
        }
      />
    </section>
  );
}

/** Whether the server fell back to UTC for a browser in another zone (DEMO-05). */
function useUtcFallback(enabled: boolean): boolean {
  const session = useGetSession({ query: { enabled, retry: false } });
  const browser = new Intl.DateTimeFormat().resolvedOptions().timeZone;
  return session.data?.organization.timeZone === "UTC" && browser !== "UTC";
}

type Entering = ReturnType<typeof useEnterAs>;

// What a start shows: the checklist until the server has answered and every line is done, then
// the "ready" screen; a refusal or a failure with what to do next. Null while nothing is starting.
function StartScreens({
  state,
  canResume,
  utc,
  entering,
  actions,
}: {
  state: StartState;
  canResume: boolean;
  utc: boolean;
  entering: Entering;
  actions: { retry: () => void; reset: () => void };
}) {
  const [checklistDone, setChecklistDone] = useState(false);
  const onDone = useCallback(() => setChecklistDone(true), []);
  const ready = state.phase === "ready";
  if (state.phase === "working" || state.phase === "stalled" || (ready && !checklistDone)) {
    return (
      <ProvisioningScreen
        answered={ready}
        slow={state.phase === "working" && state.slow}
        stalled={state.phase === "stalled"}
        onRetry={actions.retry}
        onDone={onDone}
      />
    );
  }
  if (ready) {
    return (
      <ReadyScreen
        people={state.started.people}
        expiresAt={state.started.expiresAt}
        current={undefined}
        utc={utc}
        onEnter={entering.enter}
      />
    );
  }
  if (state.phase === "refused") {
    return (
      <RefusalScreen
        refusal={state.refusal}
        detail={state.detail}
        canResume={canResume}
        onResume={actions.reset}
        onRetry={actions.retry}
      />
    );
  }
  return state.phase === "failed" ? <Failed onRetry={actions.retry} /> : null;
}

// `/demo` (09-demo.md §2.1): a live demo shows the "ready" screen; the one-time flag of a user's
// click starts provisioning; anything else (a cold visit, a crawler) gets one "Start your demo"
// button, so no page load ever creates a demo (DEMO-01).
export function DemoPage({ lifetimeHours }: { lifetimeHours: number }) {
  const live = useGetDemo({ query: { retry: false } });
  const { state, run, retry, reset } = useDemoStart();
  const begun = useRef(false);
  const ready = state.phase === "ready";
  const entering = useEnterAs(ready ? "hrAdmin" : live.data?.currentPerson);
  const utc = useUtcFallback(ready || live.isSuccess);

  useEffect(() => {
    if (begun.current || live.isPending) {
      return;
    }
    begun.current = true;
    const request = takeStartRequest();
    if (request === "startOver" || (request === "start" && !live.isSuccess)) {
      void run(request);
    }
  }, [live.isPending, live.isSuccess, run]);

  if (state.phase !== "idle") {
    return (
      <StartScreens
        state={state}
        canResume={live.isSuccess}
        utc={utc}
        entering={entering}
        actions={{ retry: () => void retry(), reset }}
      />
    );
  }
  if (live.isPending) {
    // The stage alone, while the page asks whether this browser has a live demo.
    return null;
  }
  if (live.isSuccess) {
    return (
      <ReadyScreen
        people={live.data.people}
        expiresAt={live.data.expiresAt}
        current={live.data.currentPerson}
        utc={utc}
        onEnter={entering.enter}
      />
    );
  }
  return <ColdStart lifetimeHours={lifetimeHours} onStart={() => void run("start")} />;
}
