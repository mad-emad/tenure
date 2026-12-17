"use client";

import { Login2Icon } from "@solar-icons/react/linear/login-2";
import { type FormEvent, type ReactNode, useMemo, useState, useSyncExternalStore } from "react";
import { AuthCard } from "@/components/shared/auth-card";
import { CredentialInput } from "@/components/shared/credential-input";
import { FormError } from "@/components/shared/field";
import { FieldFrame } from "@/components/shared/field-frame";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";
import { startDemo, switchDemoPerson } from "@/lib/api/generated/demo/demo";
import { DemoPersonKey } from "@/lib/api/generated/model";
import { ApiError, problemMessage } from "@/lib/api/problem";
import {
  type DemoReturn,
  forgetDemoReturn,
  liveDemoReturn,
  parseDemoReturn,
} from "@/lib/demo-return";
import { routes } from "@/lib/routes";

// What stands in the password box: dots, since a demo person has no password (SEED-11). It is
// shown and never sent.
const dots = "demo-session";

function subscribe(onChange: () => void): () => void {
  window.addEventListener("storage", onChange);
  return () => window.removeEventListener("storage", onChange);
}

/** The kept demo of this browser: `undefined` until the browser has been asked. */
function useDemoReturn(): DemoReturn | null | undefined {
  const raw = useSyncExternalStore(
    subscribe,
    () => liveDemoReturn(),
    () => undefined,
  );
  return useMemo(() => (raw === undefined ? undefined : parseDemoReturn(raw)), [raw]);
}

// Signs the visitor back in to their demo (09-demo.md DEMO-03, DEMO-28): the start key answers
// again with a session for the same workspace, as its HR Admin, and a switch makes it the person
// who signed out. A demo that ended meanwhile goes to the page that says so.
function ReturnForm({
  saved,
  email,
  onOther,
}: {
  saved: DemoReturn;
  email: string;
  onOther: () => void;
}) {
  const [pending, setPending] = useState(false);
  const [error, setError] = useState<string>();

  async function enter(event: FormEvent) {
    event.preventDefault();
    setPending(true);
    setError(undefined);
    try {
      await startDemo(
        { timeZone: new Intl.DateTimeFormat().resolvedOptions().timeZone },
        { headers: { "Idempotency-Key": saved.key } },
      );
      if (saved.person !== null && saved.person !== DemoPersonKey.hrAdmin) {
        await switchDemoPerson({ person: saved.person });
      }
      // A full navigation, so the server layouts read the new cookie.
      window.location.assign(routes.home);
    } catch (problem) {
      if (problem instanceof ApiError && problem.code === "demo.expired") {
        forgetDemoReturn();
        window.location.assign(routes.demoEnded);
        return;
      }
      setError(problemMessage(problem));
      setPending(false);
    }
  }

  return (
    <AuthCard title="Sign in" description="You signed out of the demo. Sign in to carry on in it.">
      <form noValidate className="flex flex-col gap-4" onSubmit={(event) => void enter(event)}>
        <FieldFrame label="Email">
          {(control) => (
            <CredentialInput
              {...control}
              type="email"
              label="Email"
              autoComplete="off"
              value={email}
              readOnly
              disabled
            />
          )}
        </FieldFrame>
        <FieldFrame label="Password" hint="The demo needs no password.">
          {(control) => (
            <CredentialInput
              {...control}
              type="password"
              label="Password"
              autoComplete="off"
              value={dots}
              readOnly
              disabled
            />
          )}
        </FieldFrame>
        <FormError message={error} />
        <Button type="submit" pending={pending}>
          <Login2Icon aria-hidden />
          Sign in
        </Button>
        <Button variant="link" className="self-center" onClick={onOther}>
          Use another account
        </Button>
      </form>
    </AuthCard>
  );
}

function Waiting() {
  return (
    <AuthCard title="Sign in">
      <div aria-hidden className="flex flex-col gap-4">
        <Skeleton className="h-16" />
        <Skeleton className="h-16" />
        <Skeleton className="h-10" />
      </div>
    </AuthCard>
  );
}

/**
 * The sign-in page of a browser that signed out of a demo: the person who signed out, filled in
 * and locked, and a "Sign in" that brings them back. Any other browser, and "Use another
 * account", get the ordinary form (`children`). `returning` is set on the way out of the demo, so
 * the ordinary form does not flash before the browser's record has been read.
 */
export function DemoReturnGate({
  returning,
  children,
}: {
  returning: boolean;
  children: ReactNode;
}) {
  const saved = useDemoReturn();
  const [other, setOther] = useState(false);
  if (other) {
    return children;
  }
  if (saved === undefined) {
    return returning ? <Waiting /> : children;
  }
  if (saved === null || saved.email === null) {
    return children;
  }
  return <ReturnForm saved={saved} email={saved.email} onOther={() => setOther(true)} />;
}
