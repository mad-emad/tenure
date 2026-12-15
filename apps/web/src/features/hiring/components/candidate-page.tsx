"use client";
import { UserCheckRoundedIcon } from "@solar-icons/react/linear/user-check-rounded";
import { TrashBinTrashIcon } from "@solar-icons/react/linear/trash-bin-trash";
import { PenIcon } from "@solar-icons/react/linear/pen";
import { ClipboardAddIcon } from "@solar-icons/react/linear/clipboard-add";
import { useState, type ComponentType, type ReactNode } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useQueryClient } from "@tanstack/react-query";
import { Button } from "@/components/ui/button";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { ErrorState } from "@/components/shared/error-state";
import { PageSkeleton } from "@/components/shared/skeletons";
import {
  useDeleteCandidate,
  useGetCandidate,
  getListCandidatesQueryKey,
  getListMyFeedbackRequestsQueryKey,
} from "@/lib/api/generated/hiring/hiring";
import { refreshOnStateChanged } from "@/lib/api/problem";
import { routes } from "@/lib/routes";
import { useInvalidateHiring } from "../hooks/use-invalidate-hiring";
import { label } from "../schemas";
import { CandidateForm } from "./candidate-form";
import { TaskCard, TaskDialog } from "./candidate-tasks";
import type { CandidateDetailResponse } from "@/lib/api/generated/model";
import { Offer, OfferPay } from "./offer";
export function CandidatePage({
  id,
  hireForm,
}: {
  id: string;
  hireForm: ComponentType<{
    candidate: CandidateDetailResponse;
    pay: ReactNode;
    onCancel: () => void;
  }>;
}) {
  const query = useGetCandidate(id);

  const [dialog, setDialog] = useState<"edit" | "task" | "delete" | "hire" | null>(null);
  const close = () => setDialog(null);
  if (query.isPending) return <PageSkeleton />;
  if (query.isError) return <ErrorState error={query.error} onRetry={() => void query.refetch()} />;
  const candidate = query.data;
  const { can, tasks, hiredEmployee } = candidate;
  const HireForm = hireForm;
  if (dialog === "hire" && can.hire && candidate.offer)
    return (
      <HireForm candidate={candidate} pay={<OfferPay offer={candidate.offer} />} onCancel={close} />
    );
  return (
    <Page>
      <CandidateHeader candidate={candidate} setDialog={setDialog} />
      <p className="wrap-anywhere">
        {[candidate.email, candidate.phone, candidate.department?.name].filter(Boolean).join(" · ")}
      </p>
      {hiredEmployee ? (
        <Link className="underline" href={routes.person(hiredEmployee.id)}>
          View employee {hiredEmployee.employeeNumber}
        </Link>
      ) : null}
      <Offer candidate={candidate} />
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h2 className="font-semibold">Tasks ({tasks.length})</h2>
        {can.addTask ? (
          <Button variant="outline" onClick={() => setDialog("task")}>
            <ClipboardAddIcon aria-hidden />
            {tasks.length ? "Add task" : "Start preboarding"}
          </Button>
        ) : null}
      </div>
      {tasks.map((task) => (
        <TaskCard key={task.id} task={task} />
      ))}
      <CandidateDialogs dialog={dialog} candidate={candidate} close={close} />
    </Page>
  );
}

function DeleteCandidate({
  candidate,
  close,
}: {
  candidate: CandidateDetailResponse;
  close: () => void;
}) {
  const { id } = candidate;
  const router = useRouter();
  const client = useQueryClient();
  const remove = useDeleteCandidate();
  const refresh = useInvalidateHiring(id);
  return (
    <ConfirmDialog
      open
      onOpenChange={(open) => {
        if (!open) close();
      }}
      title={"Delete " + candidate.name + "?"}
      description="This permanently removes the candidate, tasks, offer and documents."
      confirmLabel="Delete candidate"
      destructive
      onConfirm={async () => {
        try {
          await remove.mutateAsync({ id });
        } catch (error) {
          // Hired meanwhile (HIRE-05): reload, so the page no longer offers Delete (X-43).
          refreshOnStateChanged(error, refresh);
          throw error;
        }
        await Promise.all(
          [getListCandidatesQueryKey(), getListMyFeedbackRequestsQueryKey()].map((queryKey) =>
            client.invalidateQueries({ queryKey }),
          ),
        );
        router.replace(routes.admin.hiring);
      }}
    />
  );
}

function CandidateHeader({
  candidate,
  setDialog,
}: {
  candidate: CandidateDetailResponse;
  setDialog: (dialog: "edit" | "delete" | "hire") => void;
}) {
  const { can } = candidate;
  return (
    <PageHeader
      title={candidate.name}
      description={candidate.jobTitle + " · " + label(candidate.stage)}
      actions={
        <>
          {can.hire ? (
            <Button onClick={() => setDialog("hire")}>
              <UserCheckRoundedIcon aria-hidden />
              Hire
            </Button>
          ) : null}
          {can.edit ? (
            <Button variant="outline" onClick={() => setDialog("edit")}>
              <PenIcon aria-hidden />
              Edit
            </Button>
          ) : null}
          {can.delete ? (
            <Button variant="ghost" onClick={() => setDialog("delete")}>
              <TrashBinTrashIcon aria-hidden />
              Delete
            </Button>
          ) : null}
        </>
      }
    />
  );
}

function CandidateDialogs({
  dialog,
  candidate,
  close,
}: {
  dialog: "edit" | "task" | "delete" | "hire" | null;
  candidate: CandidateDetailResponse;
  close: () => void;
}) {
  return (
    <>
      {" "}
      {dialog === "edit" ? <CandidateForm candidate={candidate} close={close} /> : null}
      {dialog === "task" ? <TaskDialog id={candidate.id} close={close} /> : null}
      {dialog === "delete" ? <DeleteCandidate candidate={candidate} close={close} /> : null}
    </>
  );
}
