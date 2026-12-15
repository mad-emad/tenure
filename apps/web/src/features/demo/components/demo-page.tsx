"use client";

import { DangerTriangleIcon } from "@solar-icons/react/linear/danger-triangle";
import { StarsMinimalisticIcon } from "@solar-icons/react/linear/stars-minimalistic";
import { RestartIcon } from "@solar-icons/react/linear/restart";
import { PlayIcon } from "@solar-icons/react/linear/play";
import { useCallback, useEffect, useRef, useState } from "react";
import { Skeleton } from "@/components/ui/skeleton";
import { Button } from "@/components/ui/button";
import { useGetDemo } from "@/lib/api/generated/demo/demo";
import { useGetSession } from "@/lib/api/generated/identity/identity";
import { demoFacts } from "../demo-facts";
import { takeStartRequest } from "../demo-storage";
import { type StartState, useDemoStart } from "../hooks/use-demo-start";
import { useEnterAs } from "../hooks/use-enter-as";
import { ProvisioningScreen } from "./provisioning-screen";
import { ReadyScreen } from "./ready-screen";
import { RefusalScreen } from "./refusal-screen";
import { Arrive, Eyebrow, StageFacts } from "./stage-parts";

function ColdStart({ lifetimeHours, onStart }: { lifetimeHours: number; onStart: () => void }) {
  return (
    <>
      <Arrive order={0}>
        <Eyebrow icon={StarsMinimalisticIcon}>Live demo</Eyebrow>
      </Arrive>
      <Arrive order={1} className="flex flex-col gap-4">
        <h1>Try Tenure in a private workspace</h1>
        <p className="text-base text-pretty text-muted-foreground">
          A made-up company of 56 people with leave, attendance, expenses and documents. You choose
          who to be. Nothing to sign up for.
        </p>
      </Arrive>
      <Arrive order={2}>
        <Button onClick={onStart}>
          <PlayIcon aria-hidden />
          Start your demo
        </Button>
      </Arrive>
      <Arrive order={3}>
        <StageFacts facts={demoFacts(lifetimeHours)} />
      </Arrive>
    </>
  );
}

function Failed({ onRetry }: { onRetry: () => void }) {
  return (
    <section className="flex flex-col gap-6" role="alert">
      <Arrive order={0}>
        <Eyebrow icon={DangerTriangleIcon}>Not started</Eyebrow>
      </Arrive>
      <Arrive order={1} className="flex flex-col gap-4">
        <h1>The demo could not be started</h1>
        <p className="text-base text-muted-foreground">Something went wrong. Try again.</p>
      </Arrive>
      <Arrive order={2}>
        <Button onClick={onRetry}>
          <RestartIcon aria-hidden />
          Try again
        </Button>
      </Arrive>
    </section>
  );
}

// The stage while the page asks whether this browser has a live demo.
function StageSkeleton() {
  return (
    <div aria-hidden className="flex flex-col gap-4">
      <Skeleton className="h-8 w-28" />
      <Skeleton className="h-11 w-full" />
      <Skeleton className="h-11 w-3/4" />
      <Skeleton className="h-5 w-full" />
      <Skeleton className="h-5 w-2/3" />
    </div>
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
  lifetimeHours,
  canResume,
  utc,
  entering,
  actions,
}: {
  state: StartState;
  lifetimeHours: number;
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
        lifetimeHours={lifetimeHours}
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
        counts={state.started.counts}
        current={undefined}
        utc={utc}
        pending={entering.pending}
        onEnter={(person) => void entering.enter(person)}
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
        lifetimeHours={lifetimeHours}
        canResume={live.isSuccess}
        utc={utc}
        entering={entering}
        actions={{ retry: () => void retry(), reset }}
      />
    );
  }
  if (live.isPending) {
    return <StageSkeleton />;
  }
  if (live.isSuccess) {
    return (
      <ReadyScreen
        people={live.data.people}
        expiresAt={live.data.expiresAt}
        counts={undefined}
        current={live.data.currentPerson}
        utc={utc}
        pending={entering.pending}
        onEnter={(person) => void entering.enter(person)}
      />
    );
  }
  return <ColdStart lifetimeHours={lifetimeHours} onStart={() => void run("start")} />;
}
