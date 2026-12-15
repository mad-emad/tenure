"use client";

import { CheckCircleIcon } from "@solar-icons/react/linear/check-circle";
import { CloseIcon } from "@solar-icons/react/linear/close";
import { DangerCircleIcon } from "@solar-icons/react/linear/danger-circle";
import { DangerTriangleIcon } from "@solar-icons/react/linear/danger-triangle";
import { InfoCircleIcon } from "@solar-icons/react/linear/info-circle";
import { toast, Toaster as Sonner } from "sonner";
import { ApiError } from "@/lib/api/problem";

type Tone = "success" | "error" | "info" | "warning";

const toneIcons: Record<Tone, { icon: typeof InfoCircleIcon; className: string }> = {
  success: { icon: CheckCircleIcon, className: "text-success-foreground" },
  error: { icon: DangerCircleIcon, className: "text-danger-foreground" },
  info: { icon: InfoCircleIcon, className: "text-info-foreground" },
  warning: { icon: DangerTriangleIcon, className: "text-warning-foreground" },
};

// Success and info close after 4 seconds, warning and error after 8 (UI-35).
const toneDuration: Record<Tone, number> = {
  success: 4000,
  info: 4000,
  warning: 8000,
  error: 8000,
};

function ToneIcon({ tone }: { tone: Tone }) {
  const { icon: Icon, className } = toneIcons[tone];
  return (
    <span className="flex size-7 items-center justify-center rounded-lg border border-foreground/10 bg-card">
      <Icon aria-hidden className={`size-5 ${className}`} />
    </span>
  );
}

function show(tone: Tone, title: string, description?: string) {
  toast[tone](title, {
    description,
    duration: toneDuration[tone],
    icon: <ToneIcon tone={tone} />,
  });
}

/** The only way to show a toast (UI-35). */
export const notify = {
  success: (title: string, description?: string) => show("success", title, description),
  error: (title: string, description?: string) => show("error", title, description),
  info: (title: string, description?: string) => show("info", title, description),
  warning: (title: string, description?: string) => show("warning", title, description),
  /** A failed mutation outside a form (WEB-41): the API's detail or title, the trace id on a 5xx. */
  problem: (error: unknown) => {
    const problem = error instanceof ApiError ? error : null;
    const title = problem?.detail ?? problem?.title ?? "Something went wrong. Try again.";
    const trace =
      problem !== null && problem.status >= 500 && problem.traceId !== undefined
        ? `Trace id: ${problem.traceId}`
        : undefined;
    show("error", title, trace);
  },
};

// The toast host: top centre from `md`, bottom centre below it, at most two visible (UI-35).
export function Toaster({ position }: { position: "top-center" | "bottom-center" }) {
  return (
    <Sonner
      position={position}
      visibleToasts={2}
      closeButton
      icons={{ close: <CloseIcon aria-hidden className="size-4" /> }}
      gap={8}
      toastOptions={{
        unstyled: true,
        closeButtonAriaLabel: "Close notification",
        classNames: {
          toast:
            "flex w-[var(--width)] max-w-[calc(100vw-2rem)] items-start gap-3 rounded-lg border border-foreground/10 bg-glass/85 p-3 shadow-card backdrop-blur-[10px]",
          title: "text-sm text-foreground",
          description: "text-xs text-muted-foreground",
          icon: "shrink-0",
          closeButton:
            "order-last ms-auto flex size-6 items-center justify-center rounded-md text-muted-foreground hover:bg-accent",
        },
      }}
    />
  );
}
