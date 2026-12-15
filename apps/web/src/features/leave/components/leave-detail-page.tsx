"use client";

import { CloseCircleIcon } from "@solar-icons/react/linear/close-circle";
import { CheckCircleIcon } from "@solar-icons/react/linear/check-circle";
import { CalendarXIcon } from "@solar-icons/react/linear/calendar-x";
import Link from "next/link";
import { type ReactNode, useState } from "react";
import { EmptyState } from "@/components/shared/empty-state";
import { ErrorState } from "@/components/shared/error-state";
import { DateText, Duration } from "@/components/shared/format";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { PageSkeleton } from "@/components/shared/skeletons";
import { StatusBadge } from "@/components/shared/status-badge";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { useGetLeaveRequest } from "@/lib/api/generated/leave/leave";
import type { LeaveRequestResponse } from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";
import { type LeaveAction, LeaveDecisionDialog } from "./leave-decision-dialog";

function Definition({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="min-w-0 break-words">
      <dt className="text-sm text-muted-foreground">{label}</dt>
      <dd>{children}</dd>
    </div>
  );
}
function halvesText(halves: string[]) {
  return halves.length > 1 ? "Full day" : halves[0] === "morning" ? "Morning" : "Afternoon";
}

function RequestFacts({ request }: { request: LeaveRequestResponse }) {
  return (
    <Card>
      <dl className="grid gap-4 sm:grid-cols-2">
        <Definition label="Status">
          <StatusBadge status={request.status} />
        </Definition>
        <Definition label="Dates">
          <DateText value={request.startDate} show="range" end={request.endDate} />
        </Definition>
        <Definition label="Days counted">
          <Duration days={request.total} />
        </Definition>
        <Definition label="Submitted">
          <DateText value={request.createdAt} show="dateTime" />
        </Definition>
        {request.reason && (
          <Definition label="Reason">
            <span className="whitespace-pre-wrap">{request.reason}</span>
          </Definition>
        )}
        {request.waitingFor.length > 0 && (
          <Definition label="Waiting for">
            {request.waitingFor.map((person) => person.name).join(", ")}
          </Definition>
        )}
        {request.employmentEndsOn && (
          <Definition label="Employment">
            Employment ends on <DateText value={request.employmentEndsOn} />
          </Definition>
        )}
        {request.decidedAt && (
          <Definition label="Decision">
            {request.decidedBy?.name ?? "Approved automatically"} ·{" "}
            <DateText value={request.decidedAt} show="dateTime" />
          </Definition>
        )}
        {request.cancelledAt && (
          <Definition label="Cancelled by">
            {request.cancelledBy?.name} · <DateText value={request.cancelledAt} show="dateTime" />
          </Definition>
        )}
        {request.decisionNote && (
          <Definition label="Decision note">
            <span className="whitespace-pre-wrap">{request.decisionNote}</span>
          </Definition>
        )}
        {request.balance && (
          <Definition label="Available now">
            <Duration days={request.balance.availableNow} />
          </Definition>
        )}
        {request.lowestProjectedBalance !== null && (
          <Definition label="Lowest projected balance">
            <Duration days={request.lowestProjectedBalance} />
          </Definition>
        )}
      </dl>
    </Card>
  );
}

function RequestDays({ request }: { request: LeaveRequestResponse }) {
  return (
    <Card>
      <h2 className="font-semibold">Requested days</h2>
      {request.days.length === 0 ? (
        <EmptyState icon={CalendarXIcon} title="This request has no days." />
      ) : (
        <ul className="grid gap-2">
          {request.days.map((day) => (
            <li key={day.date} className="flex flex-wrap justify-between gap-2 border-b py-2">
              <span>
                <DateText value={day.date} /> · {halvesText(day.halves)}
              </span>
              <Duration days={day.cost} />
            </li>
          ))}
        </ul>
      )}
      {request.otherReportsAway.length > 0 && (
        <>
          <h2 className="font-semibold">Other direct reports away</h2>
          <ul className="grid gap-2">
            {request.otherReportsAway.map((entry) => (
              <li key={`${entry.requestId}-${entry.date}`}>
                <Link className="underline" href={routes.leaveRequest(entry.requestId)}>
                  {entry.employee.name}
                </Link>
                {" · "}
                <DateText value={entry.date} /> · {halvesText(entry.halves)}
              </li>
            ))}
          </ul>
        </>
      )}
    </Card>
  );
}

export function LeaveDetailPage({ id }: { id: string }) {
  const record = useGetLeaveRequest(id);
  const [action, setAction] = useState<LeaveAction | null>(null);
  if (record.isPending) return <PageSkeleton />;
  if (record.isError)
    return (
      <Page>
        <PageHeader title="Leave request" />
        <ErrorState variant="page" error={record.error} onRetry={() => void record.refetch()} />
      </Page>
    );
  const request = record.data;
  return (
    <Page>
      <PageHeader
        title={request.policy.name}
        description={request.employee.name}
        actions={
          <>
            {request.can.cancel && (
              <Button variant="outline" onClick={() => setAction("cancel")}>
                <CloseCircleIcon aria-hidden />
                Cancel request
              </Button>
            )}
            {request.can.reject && (
              <Button variant="outline" onClick={() => setAction("reject")}>
                <CloseCircleIcon aria-hidden />
                Reject
              </Button>
            )}
            {request.can.approve && (
              <Button onClick={() => setAction("approve")}>
                <CheckCircleIcon aria-hidden />
                Approve
              </Button>
            )}
          </>
        }
      />
      <RequestFacts request={request} />
      <RequestDays request={request} />
      {action && (
        <LeaveDecisionDialog
          id={id}
          action={action}
          onClose={() => setAction(null)}
          needsNote={
            action === "reject" || (action === "cancel" && request.can.cancellationNeedsNote)
          }
        />
      )}
    </Page>
  );
}
