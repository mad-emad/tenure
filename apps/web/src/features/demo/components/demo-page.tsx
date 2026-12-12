"use client";

import { useCallback, useEffect, useRef, useState } from "react";
import { PageSkeleton } from "@/components/shared/skeletons";
import { Button } from "@/components/ui/button";
import { useGetDemo } from "@/lib/api/generated/demo/demo";
import { useGetSession } from "@/lib/api/generated/identity/identity";
import { takeStartRequest } from "../demo-storage";
import { type StartState, useDemoStart } from "../hooks/use-demo-start";
import { useEnterAs } from "../hooks/use-enter-as";
import { ProvisioningScreen } from "./provisioning-screen";
import { ReadyScreen } from "./ready-screen";
import { RefusalScreen } from "./refusal-screen";

function ColdStart({ onStart }: { onStart: () => void }) {
  return (
    <section className="flex w-full max-w-md flex-col items-center gap-4 text-center">
      <h1 className="text-2xl font-semibold text-balance">Try Tenure in a private workspace</h1>
      <p className="text-sm text-muted-foreground">
        A made-up company of 56 people with leave, attendance, expenses and documents. You choose
        who to be. Nothing to sign up for.
      </p>
      <Button size="lg" onClick={onStart}>
        Start your demo
      </Button>
    </section>
  );
}

function Failed({ onRetry }: { onRetry: () => void }) {
  return (
    <section className="flex flex-col items-center gap-4 text-center" role="alert">
      <h1 className="text-xl font-semibold">The demo could not be started</h1>
      <p className="text-sm text-muted-foreground">Something went wrong. Try again.</p>
      <Button onClick={onRetry}>Try again</Button>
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
    return <PageSkeleton />;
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
  return <ColdStart onStart={() => void run("start")} />;
}
