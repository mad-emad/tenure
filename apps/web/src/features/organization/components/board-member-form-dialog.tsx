"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useForm } from "react-hook-form";
import { Field } from "@/components/shared/field";
import { FormDialog } from "@/components/shared/form-dialog";
import { notify } from "@/components/shared/notify";
import type { BoardMemberResponse } from "@/lib/api/generated/model";
import {
  useCreateBoardMember,
  useUpdateBoardMember,
} from "@/lib/api/generated/organization/organization";
import { applyProblemDetails } from "@/lib/api/problem";
import { useInvalidateAbout } from "../hooks/use-invalidate-about";
import { type BoardMemberFormValues, boardMemberSchema, boardRoleOptions } from "../schemas";

type BoardMemberFormDialogProps = { member: BoardMemberResponse | null; onClose: () => void };

// Adds a board member, or edits one when `member` is given (ORG-43). A board member is not a
// person record; the picture is changed on the page.
export function BoardMemberFormDialog({ member, onClose }: BoardMemberFormDialogProps) {
  const invalidate = useInvalidateAbout();
  const create = useCreateBoardMember({ mutation: { onSuccess: invalidate } });
  const update = useUpdateBoardMember({ mutation: { onSuccess: invalidate } });
  const form = useForm<BoardMemberFormValues>({
    resolver: zodResolver(boardMemberSchema),
    defaultValues: { name: member?.name ?? "", role: member?.role ?? "member" },
  });

  async function submit(values: BoardMemberFormValues) {
    try {
      if (member === null) {
        await create.mutateAsync({ data: values });
      } else {
        await update.mutateAsync({ id: member.id, data: values });
      }
      notify.success(member === null ? "Board member added." : "Board member saved.");
      onClose();
    } catch (error) {
      applyProblemDetails(form, error);
    }
  }

  return (
    <FormDialog
      open
      onOpenChange={(open) => (open ? undefined : onClose())}
      title={member === null ? "Add board member" : "Edit board member"}
      form={form}
      onSubmit={submit}
      submitLabel={member === null ? "Add board member" : "Save"}
    >
      <Field variant="text" control={form.control} name="name" label="Name" required />
      <Field
        variant="select"
        control={form.control}
        name="role"
        label="Role"
        required
        options={boardRoleOptions}
      />
    </FormDialog>
  );
}
