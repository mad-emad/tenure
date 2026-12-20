"use client";

import { UndoLeftIcon } from "@solar-icons/react/linear/undo-left";
import { CloseIcon } from "@solar-icons/react/linear/close";
import { CheckIcon } from "@solar-icons/react/linear/check";
import { useRouter } from "next/navigation";
import { type ReactNode, useState } from "react";
import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { ErrorState } from "@/components/shared/error-state";
import { DateText } from "@/components/shared/format";
import { notify } from "@/components/shared/notify";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { PageSkeleton } from "@/components/shared/skeletons";
import { StatusBadge } from "@/components/shared/status-badge";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import {
  useApproveAttendanceCorrection,
  useGetAttendanceCorrection,
  useWithdrawAttendanceCorrection,
} from "@/lib/api/generated/attendance/attendance";
import type { CorrectionResponse } from "@/lib/api/generated/model";
import { refreshOnStateChanged } from "@/lib/api/problem";
import { formatDate } from "@/lib/format";
import { routes } from "@/lib/routes";
import { useInvalidateCorrections } from "../hooks/use-invalidate-attendance";
import { RejectCorrectionDialog } from "./reject-correction-dialog";

function Item({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="flex flex-col gap-1">
      <dt className="text-sm text-muted-foreground">{label}</dt>
      <dd>{children}</dd>
    </div>
  );
}

// X-47: an automatic approval has a time and a note but no decider.
function decisionLabel(correction: CorrectionResponse): string {
  if (correction.status === "rejected") {
    return "Rejected by";
  }
  return correction.decidedBy === null ? "Approved automatically" : "Approved by";
}

function Details({ correction }: { correction: CorrectionResponse }) {
  const current = correction.currentPunches;
  return (
    <Card>
      <dl className="grid gap-4 sm:grid-cols-2">
        <Item label="Status">
          <StatusBadge status={correction.status} />
        </Item>
        <Item label="Requested">
          <DateText value={correction.createdAt} show="dateTime" />
        </Item>
        <Item label="Proposed check-in">
          <DateText value={correction.proposedCheckIn.at} show="dateTime" />
        </Item>
        <Item label="Proposed check-out">
          <DateText value={correction.proposedCheckOut.at} show="dateTime" />
        </Item>
        <Item label="Recorded now">
          {current.length === 0 ? (
            "Nothing recorded"
          ) : (
            <ul className="flex flex-wrap gap-x-4">
              {current.map((p) => (
                <li key={p.id}>
                  {p.kind === "checkIn" ? "In" : "Out"}{" "}
                  <DateText value={p.occurredAt} show="time" />
                </li>
              ))}
            </ul>
          )}
        </Item>
        {correction.employmentEndsOn === null ? null : (
          <Item label="Employment">
            Employment ends on <DateText value={correction.employmentEndsOn} />
          </Item>
        )}
        {correction.status === "waiting" && correction.waitingFor.length > 0 ? (
          <Item label="Waiting for">{correction.waitingFor.map((p) => p.name).join(", ")}</Item>
        ) : null}
        <Item label="Reason">
          <p className="whitespace-pre-line">{correction.reason}</p>
        </Item>
        {correction.decidedAt === null ? null : (
          <Item label={decisionLabel(correction)}>
            {correction.decidedBy === null ? null : `${correction.decidedBy.name}, `}
            <DateText value={correction.decidedAt} show="dateTime" />
            {correction.decisionNote === "" ? null : (
              <p className="whitespace-pre-line text-muted-foreground">{correction.decisionNote}</p>
            )}
          </Item>
        )}
      </dl>
    </Card>
  );
}

type Dialog = "approve" | "reject" | "withdraw" | null;

// The header's actions, each only when the API allows it (API-25).
function CorrectionActions({
  can,
  onSelect,
}: {
  can: { withdraw: boolean; reject: boolean; approve: boolean };
  onSelect: (dialog: Dialog) => void;
}) {
  return (
    <>
      {can.withdraw ? (
        <Button variant="outline" onClick={() => onSelect("withdraw")}>
          <UndoLeftIcon aria-hidden />
          Withdraw
        </Button>
      ) : null}
      {can.reject ? (
        <Button variant="outline" onClick={() => onSelect("reject")}>
          <CloseIcon aria-hidden />
          Reject
        </Button>
      ) : null}
      {can.approve ? (
        <Button onClick={() => onSelect("approve")}>
          <CheckIcon aria-hidden />
          Approve
        </Button>
      ) : null}
    </>
  );
}

// One attendance correction (ATT-50 to ATT-55), for the person, their manager and Admins. The
// actions are the API's `can` flags: nobody decides their own request (AUTHZ-10).
export function CorrectionDetailPage({ id }: { id: string }) {
  const router = useRouter();
  const correction = useGetAttendanceCorrection(id);
  const invalidate = useInvalidateCorrections();
  const approve = useApproveAttendanceCorrection({ mutation: { onSuccess: invalidate } });
  // Withdrawing deletes the record (ATT-54, X-41), so the page leaves before the caches refresh;
  // refreshing first would refetch the deleted record and flash "not found".
  const withdraw = useWithdrawAttendanceCorrection();
  const [dialog, setDialog] = useState<Dialog>(null);

  if (correction.isPending) {
    return <PageSkeleton />;
  }
  if (correction.isError) {
    return (
      <Page>
        <PageHeader title="Attendance correction" />
        <ErrorState
          variant="page"
          error={correction.error}
          onRetry={() => void correction.refetch()}
        />
      </Page>
    );
  }

  const c = correction.data;
  const actions = <CorrectionActions can={c.can} onSelect={setDialog} />;
  const date = formatDate(c.date, "UTC");

  return (
    <Page>
      <PageHeader
        title={`Correction for ${date}`}
        description={c.employee.name}
        actions={actions}
      />
      <Details correction={c} />
      <ConfirmDialog
        open={dialog === "approve"}
        onOpenChange={(open) => setDialog(open ? "approve" : null)}
        title={`Approve the correction for ${date}?`}
        description="The proposed check-in and check-out replace what is recorded for that day."
        confirmLabel="Approve"
        pending={approve.isPending}
        onConfirm={async () => {
          try {
            await approve.mutateAsync({ id, data: null });
          } catch (error) {
            refreshOnStateChanged(error, invalidate);
            throw error;
          }
          notify.success("Correction approved.");
        }}
      />
      <ConfirmDialog
        open={dialog === "withdraw"}
        onOpenChange={(open) => setDialog(open ? "withdraw" : null)}
        title="Withdraw this correction?"
        description="The request is removed. You can request a new one."
        confirmLabel="Withdraw"
        destructive
        pending={withdraw.isPending}
        onConfirm={async () => {
          try {
            await withdraw.mutateAsync({ id });
          } catch (error) {
            refreshOnStateChanged(error, invalidate);
            throw error;
          }
          notify.success("Correction withdrawn.");
          router.push(routes.attendance);
          void invalidate();
        }}
      />
      {dialog === "reject" && <RejectCorrectionDialog id={id} onClose={() => setDialog(null)} />}
    </Page>
  );
}
