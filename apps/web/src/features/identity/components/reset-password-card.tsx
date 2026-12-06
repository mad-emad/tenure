"use client";

import type { Route } from "next";
import { AuthCard } from "@/components/shared/auth-card";
import { Skeleton } from "@/components/ui/skeleton";
import { routes } from "@/lib/routes";
import { useCompleteReset } from "../identity-api";
import { useFragmentToken } from "../use-fragment-token";
import { DemoPasswordNotice } from "./demo-password-notice";
import { LinkInvalid, LinkPasswordForm } from "./link-password-form";

// `/reset-password#token=…` (04-security.md SEC-22, SEC-24; 05-architecture.md WEB-07).
export function ResetPasswordCard({ demoBackHref }: { demoBackHref: Route | null }) {
  const token = useFragmentToken();
  return (
    <AuthCard title="Choose a new password">
      <ResetBody token={token} demoBackHref={demoBackHref} />
    </AuthCard>
  );
}

function ResetBody({
  token,
  demoBackHref,
}: {
  token: string | null | undefined;
  demoBackHref: Route | null;
}) {
  const completeReset = useCompleteReset();
  if (demoBackHref !== null) {
    return <DemoPasswordNotice backHref={demoBackHref} />;
  }
  if (token === undefined) {
    return <Skeleton className="h-40 w-full" />;
  }
  if (token === null) {
    return <LinkInvalid />;
  }
  return (
    <LinkPasswordForm
      submitLabel="Set password"
      demoBackHref={routes.demo}
      submit={(password) => completeReset(token, password)}
    />
  );
}
