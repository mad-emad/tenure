"use client";

import { RestartIcon } from "@solar-icons/react/linear/restart";
import { DangerCircleIcon } from "@solar-icons/react/linear/danger-circle";
import type { ReactNode } from "react";
import { Button } from "@/components/ui/button";
import { ApiError } from "@/lib/api/problem";
import { cn } from "@/lib/utils";

export type ErrorStateProps = {
  variant?: "page" | "inline";
  error: unknown;
  onRetry?: () => void;
  /** Extra actions, such as a link home on the error page (WEB-38). */
  children?: ReactNode;
};

/** What a failed load says: the problem's title and detail, or a generic sentence. */
function describe(error: unknown): {
  title: string;
  detail: string | undefined;
  traceId: string | undefined;
} {
  if (!(error instanceof ApiError)) {
    return {
      title: "Something went wrong.",
      detail: "The page could not be loaded. Try again.",
      traceId: undefined,
    };
  }
  return {
    title: error.title ?? "Something went wrong.",
    detail: error.detail,
    traceId: error.traceId,
  };
}

// A failed load (UI-44, WEB-41): the server's problem message, its trace id, and "Try again".
// Never a stack trace or an exception message.
export function ErrorState({ variant = "inline", error, onRetry, children }: ErrorStateProps) {
  const { title, detail, traceId } = describe(error);
  return (
    <div
      role="alert"
      className={cn(
        "flex flex-col items-center justify-center gap-4 px-4 text-center",
        variant === "page" ? "py-24" : "py-12",
      )}
    >
      <DangerCircleIcon aria-hidden className="size-8 text-danger-foreground" />
      <div className="flex max-w-md flex-col gap-2">
        <p className="text-sm font-medium">{title}</p>
        {detail === undefined ? null : <p className="text-sm text-muted-foreground">{detail}</p>}
        {traceId === undefined ? null : (
          <p className="text-xs break-all text-muted-foreground">Trace id: {traceId}</p>
        )}
      </div>
      <div className="flex flex-wrap justify-center gap-2">
        {onRetry === undefined ? null : (
          <Button variant="outline" onClick={onRetry}>
            <RestartIcon aria-hidden />
            Try again
          </Button>
        )}
        {children}
      </div>
    </div>
  );
}
