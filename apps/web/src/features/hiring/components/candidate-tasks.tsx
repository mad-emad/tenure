"use client";
import { TrashBinTrashIcon } from "@solar-icons/react/linear/trash-bin-trash";
import { PenIcon } from "@solar-icons/react/linear/pen";
import { ChatRoundLineIcon } from "@solar-icons/react/linear/chat-round-line";
import { zodResolver } from "@hookform/resolvers/zod";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { Field } from "@/components/shared/field";
import { DateField } from "@/components/shared/date-fields";
import { DateText } from "@/components/shared/format";
import { PersonPicker, type PersonOption } from "@/components/shared/person-picker";
import { FormDialog } from "@/components/shared/form-dialog";
import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { useListDirectory } from "@/lib/api/generated/people/people";
import {
  useCreateCandidateTask,
  useUpdateCandidateTask,
  useDeleteCandidateTask,
  useRecordCandidateTaskFeedback,
} from "@/lib/api/generated/hiring/hiring";
import {
  CandidateTaskStatus,
  type CandidateTaskResponse,
  type ListMyFeedbackRequestsItem,
} from "@/lib/api/generated/model";
import { applyProblemDetails, refreshOnStateChanged } from "@/lib/api/problem";
import { useInvalidateHiring } from "../hooks/use-invalidate-hiring";
import { options, label, feedbackSchema, taskSchema } from "../schemas";

type Task = CandidateTaskResponse | ListMyFeedbackRequestsItem;
type DialogProps = { close: () => void };
export function TaskDialog({
  id,
  task,
  close,
}: DialogProps & { id: string; task?: CandidateTaskResponse }) {
  const [q, setQ] = useState("");
  const list = useListDirectory({ q, pageSize: 25 });
  const provider = task?.feedbackProvider;
  const [chosen, setChosen] = useState<PersonOption | null>(
    provider ? { id: provider.id, displayName: provider.name, pictureUrl: null } : null,
  );
  const create = useCreateCandidateTask(),
    update = useUpdateCandidateTask();
  const refresh = useInvalidateHiring(id);
  const form = useForm({
    resolver: zodResolver(taskSchema),
    defaultValues: defaults(task),
  });
  const people = (list.data?.items ?? []).map((item) => ({
    id: item.id,
    displayName: item.name,
    pictureUrl: item.pictureUrl,
    secondary: item.jobTitle,
  }));
  return (
    <FormDialog
      open
      onOpenChange={(open) => {
        if (!open) close();
      }}
      form={form}
      title={task ? "Edit task" : "Add task"}
      submitLabel={task ? "Save changes" : "Add task"}
      onSubmit={async (data) => {
        try {
          if (task) await update.mutateAsync({ id, taskId: task.id, data });
          else await create.mutateAsync({ id, data });
          await refresh();
          close();
        } catch (error) {
          refreshOnStateChanged(error, refresh);
          applyProblemDetails(form, error);
        }
      }}
    >
      <Field control={form.control} variant="text" name="name" label="Task" required />
      <Field control={form.control} variant="textarea" name="description" label="Description" />
      <DateField control={form.control} name="startsOn" label="Starts" required />
      <DateField control={form.control} name="endsOn" label="Ends" required />
      <Field
        control={form.control}
        variant="custom"
        name="feedbackProviderId"
        label="Feedback provider"
        render={(field, input) => (
          <PersonPicker
            {...input}
            value={chosen}
            people={people}
            loading={list.isFetching}
            onSearch={setQ}
            onChange={(person) => {
              setChosen(person);
              field.onChange(person?.id ?? null);
            }}
          />
        )}
      />
    </FormDialog>
  );
}
function FeedbackDialog({ task, close }: DialogProps & { task: Task }) {
  const record = useRecordCandidateTaskFeedback();
  const refresh = useInvalidateHiring(task.candidateId);
  const form = useForm({
    resolver: zodResolver(feedbackSchema),
    defaultValues: { status: task.status, feedback: task.feedback },
  });
  return (
    <FormDialog
      open
      onOpenChange={(open) => {
        if (!open) close();
      }}
      form={form}
      title="Record feedback"
      submitLabel="Save feedback"
      onSubmit={async (data) => {
        try {
          await record.mutateAsync({ id: task.candidateId, taskId: task.id, data });
          await refresh();
          close();
        } catch (error) {
          refreshOnStateChanged(error, refresh);
          applyProblemDetails(form, error);
        }
      }}
    >
      <Field
        variant="select"
        name="status"
        label="Status"
        options={options(CandidateTaskStatus)}
        control={form.control}
        required
      />
      <Field variant="textarea" name="feedback" label="Feedback" control={form.control} />
    </FormDialog>
  );
}
export function TaskCard({ task }: { task: Task }) {
  const [dialog, setDialog] = useState<"edit" | "delete" | "feedback" | null>(null);
  const close = () => setDialog(null);
  const remove = useDeleteCandidateTask();
  const refresh = useInvalidateHiring(task.candidateId);
  return (
    <Card className="wrap-anywhere">
      <h3 className="font-semibold">{task.name}</h3>
      <p className="text-sm text-muted-foreground">
        {label(task.status)} · <DateText value={task.startsOn} show="range" end={task.endsOn} />
      </p>
      <TaskSummary task={task} />{" "}
      <div className="flex flex-wrap gap-2">
        {task.canRecordFeedback ? (
          <Button variant="outline" onClick={() => setDialog("feedback")}>
            <ChatRoundLineIcon aria-hidden />
            Record feedback
          </Button>
        ) : null}
        {"canEdit" in task && task.canEdit ? (
          <Button variant="ghost" onClick={() => setDialog("edit")}>
            <PenIcon aria-hidden />
            Edit task
          </Button>
        ) : null}
        {"canDelete" in task && task.canDelete ? (
          <Button variant="ghost" onClick={() => setDialog("delete")}>
            <TrashBinTrashIcon aria-hidden />
            Delete task
          </Button>
        ) : null}
      </div>
      {dialog === "feedback" ? <FeedbackDialog task={task} close={close} /> : null}
      {dialog === "edit" && "canEdit" in task ? (
        <TaskDialog id={task.candidateId} task={task} close={close} />
      ) : null}
      <ConfirmDialog
        open={dialog === "delete"}
        onOpenChange={(open) => {
          if (!open) close();
        }}
        title={"Delete " + task.name + "?"}
        description="This also removes any recorded feedback."
        confirmLabel="Delete task"
        destructive
        onConfirm={async () => {
          try {
            await remove.mutateAsync({ id: task.candidateId, taskId: task.id });
          } catch (error) {
            // Hired meanwhile (HIRE-05): reload, so the task no longer offers Delete (X-43).
            refreshOnStateChanged(error, refresh);
            throw error;
          }
          await refresh();
        }}
      />
    </Card>
  );
}

function defaults(task?: CandidateTaskResponse) {
  return {
    name: task?.name ?? "",
    description: task?.description ?? "",
    startsOn: task?.startsOn ?? "",
    endsOn: task?.endsOn ?? "",
    feedbackProviderId: task?.feedbackProvider?.id ?? null,
  };
}
function TaskSummary({ task }: { task: Task }) {
  return (
    <>
      {" "}
      {"candidateName" in task ? (
        <p>
          {task.candidateName} · {task.candidateJobTitle}
        </p>
      ) : (
        <p>Feedback provider · {task.feedbackProvider?.name ?? "Unassigned"}</p>
      )}
      {task.description ? <p className="whitespace-pre-wrap">{task.description}</p> : null}
      {task.feedback ? <p className="whitespace-pre-wrap">Feedback · {task.feedback}</p> : null}
    </>
  );
}
