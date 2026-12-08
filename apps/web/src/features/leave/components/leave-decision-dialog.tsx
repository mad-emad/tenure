"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useForm } from "react-hook-form";
import { z } from "zod";
import { Field } from "@/components/shared/field";
import { FormDialog } from "@/components/shared/form-dialog";
import { notify } from "@/components/shared/notify";
import {
  useApproveLeaveRequest,
  useCancelLeaveRequest,
  useRejectLeaveRequest,
} from "@/lib/api/generated/leave/leave";
import { applyProblemDetails } from "@/lib/api/problem";
import { useInvalidateLeave } from "../hooks/use-invalidate-leave";

export type LeaveAction = "approve" | "reject" | "cancel";

const labels: Record<LeaveAction, string> = {
  approve: "Approve",
  reject: "Reject",
  cancel: "Cancel",
};
const success: Record<LeaveAction, string> = {
  approve: "Leave request approved.",
  reject: "Leave request rejected.",
  cancel: "Leave request cancelled.",
};

export function LeaveDecisionDialog({
  id,
  action,
  needsNote,
  onClose,
}: {
  id: string;
  action: LeaveAction;
  needsNote: boolean;
  onClose: () => void;
}) {
  const approve = useApproveLeaveRequest();
  const reject = useRejectLeaveRequest();
  const cancel = useCancelLeaveRequest();
  const invalidate = useInvalidateLeave();
  const form = useForm({
    resolver: zodResolver(
      z.object({
        note: z
          .string()
          .trim()
          .min(needsNote ? 1 : 0, "Enter a reason.")
          .max(500),
      }),
    ),
    defaultValues: { note: "" },
  });
  const perform =
    action === "approve"
      ? approve.mutateAsync
      : action === "reject"
        ? reject.mutateAsync
        : cancel.mutateAsync;
  const label = labels[action];
  return (
    <FormDialog
      open
      onOpenChange={(open) => {
        if (!open) onClose();
      }}
      title={`${label} leave request?`}
      form={form}
      submitLabel={`${label} request`}
      description={
        action === "cancel"
          ? "The request stays in history and its reserved days are released."
          : undefined
      }
      onSubmit={async (data) => {
        try {
          await perform({ id, data });
          await invalidate({ requestId: id });
          notify.success(success[action]);
          onClose();
        } catch (error) {
          applyProblemDetails(form, error);
        }
      }}
    >
      {(action !== "cancel" || needsNote) && (
        <Field
          variant="textarea"
          control={form.control}
          name="note"
          label={needsNote ? "Reason" : "Note"}
          required={needsNote}
        />
      )}
    </FormDialog>
  );
}
