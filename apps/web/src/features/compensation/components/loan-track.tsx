import { CheckIcon } from "@solar-icons/react/linear/check";
import { CloseIcon } from "@solar-icons/react/linear/close";
import { DateText } from "@/components/shared/format";
import type { LoanStatus } from "@/lib/api/generated/model";
import { cn } from "@/lib/utils";

type Tracked = {
  status: LoanStatus;
  submittedAt: string;
  decidedAt: string | null;
  paidOutOn: string | null;
  completedOn: string | null;
};

type Step = {
  label: string;
  on: string | null;
  /** Behind the loan, the one it waits for, still ahead of it, or where it ended. */
  state: "done" | "next" | "ahead" | "stopped";
};

const reached = { waiting: 0, approved: 1, paidOut: 2, completed: 3 } as const;

function stepsOf(loan: Tracked): Step[] {
  if (loan.status === "rejected") {
    return [
      { label: "Requested", on: loan.submittedAt, state: "done" },
      { label: "Rejected", on: loan.decidedAt, state: "stopped" },
    ];
  }
  const at = reached[loan.status];
  const steps = [
    { label: "Requested", on: loan.submittedAt },
    { label: "Approved", on: loan.decidedAt },
    { label: "Paid out", on: loan.paidOutOn },
    { label: "Completed", on: loan.completedOn },
  ];
  return steps.map((step, index) => ({
    label: step.label,
    on: index <= at ? step.on : null,
    state: index <= at ? "done" : index === at + 1 ? "next" : "ahead",
  }));
}

const marks = {
  done: "bg-primary text-primary-foreground",
  next: "border-2 border-primary",
  ahead: "bg-muted",
  stopped: "bg-danger-subtle text-danger-foreground",
} as const;

function Mark({ state }: { state: Step["state"] }) {
  return (
    <span
      aria-hidden
      className={cn("flex size-6 shrink-0 items-center justify-center rounded-full", marks[state])}
    >
      {state === "done" ? <CheckIcon className="size-4" /> : null}
      {state === "stopped" ? <CloseIcon className="size-4" /> : null}
      {state === "next" ? (
        <span className="size-2 rounded-full bg-primary motion-safe:animate-pulse" />
      ) : null}
    </span>
  );
}

// A loan's four steps in a row (LOAN-15 to LOAN-18): each reached step is ticked and dated, the
// one it waits for is ringed, and a rejected loan stops at its second step. It says at a glance
// what a status badge alone leaves to memory: how far the loan is and what comes next. The steps
// share the row's width, so the last one ends where the card does.
export function LoanTrack({ loan }: { loan: Tracked }) {
  const steps = stepsOf(loan);
  return (
    <ol aria-label="Progress" className="flex">
      {steps.map((step, index) => (
        <li
          key={step.label}
          aria-current={step.state === "next" ? "step" : undefined}
          className={cn("flex min-w-0 flex-col gap-2", index < steps.length - 1 && "flex-1")}
        >
          <div className="flex items-center">
            <Mark state={step.state} />
            {index === steps.length - 1 ? null : (
              <span
                aria-hidden
                className={cn(
                  "flex-1 border-t-2",
                  steps[index + 1]?.state === "done" ? "border-primary" : "border-border",
                )}
              />
            )}
          </div>
          <div className="flex min-w-0 flex-col pe-2 text-xs">
            <span
              className={cn(
                "truncate font-medium",
                step.state === "ahead" && "text-muted-foreground",
              )}
            >
              {step.label}
            </span>
            {step.on === null ? null : (
              <span className="text-muted-foreground">
                <span className="sm:hidden">
                  <DateText value={step.on} show="short" />
                </span>
                <span className="max-sm:hidden">
                  <DateText value={step.on} />
                </span>
              </span>
            )}
          </div>
        </li>
      ))}
    </ol>
  );
}
