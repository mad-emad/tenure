"use client";

import { useQuery } from "@tanstack/react-query";
import type { Route } from "next";
import { AuthCard } from "@/components/shared/auth-card";
import { Skeleton } from "@/components/ui/skeleton";
import { routes } from "@/lib/routes";
import { identityApi } from "../identity-api";
import { useFragmentToken } from "../use-fragment-token";
import { DemoPasswordNotice } from "./demo-password-notice";
import { isDemoRefusal, LinkInvalid, LinkPasswordForm } from "./link-password-form";

// `/activate#token=…`: greets the person with the organization's name (D70, SEC-87), then the
// password form that activates the account (SEC-24).
export function ActivateCard({ demoBackHref }: { demoBackHref: Route | null }) {
  const token = useFragmentToken();
  const preview = useQuery({
    queryKey: ["invitation-preview", token],
    queryFn: () => identityApi.previewInvitation({ token: token ?? "" }),
    enabled: demoBackHref === null && typeof token === "string",
    retry: false,
    staleTime: Number.POSITIVE_INFINITY,
  });
  const greeting = preview.data;
  return (
    <AuthCard
      title={greeting === undefined ? "Activate your account" : `Welcome, ${greeting.displayName}`}
      description={
        greeting === undefined
          ? undefined
          : `Choose a password to join ${greeting.organizationName}.`
      }
    >
      <ActivateBody
        token={token}
        demoBackHref={demoBackHref}
        pending={preview.isPending && preview.fetchStatus !== "idle"}
        error={preview.error}
      />
    </AuthCard>
  );
}

function ActivateBody({
  token,
  demoBackHref,
  pending,
  error,
}: {
  token: string | null | undefined;
  demoBackHref: Route | null;
  pending: boolean;
  error: Error | null;
}) {
  if (demoBackHref !== null || isDemoRefusal(error)) {
    return <DemoPasswordNotice backHref={demoBackHref ?? routes.demo} />;
  }
  if (token === null || error !== null) {
    return <LinkInvalid />;
  }
  if (token === undefined || pending) {
    return <Skeleton className="h-40 w-full" />;
  }
  return (
    <LinkPasswordForm
      submitLabel="Activate account"
      demoBackHref={routes.demo}
      submit={(password) => identityApi.acceptInvitation({ token, password })}
    />
  );
}
