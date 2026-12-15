"use client";
import { TrashBinTrashIcon } from "@solar-icons/react/linear/trash-bin-trash";
import { PenIcon } from "@solar-icons/react/linear/pen";
import { AddCircleIcon } from "@solar-icons/react/linear/add-circle";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { Button } from "@/components/ui/button";
import { Field } from "@/components/shared/field";
import { FormDialog } from "@/components/shared/form-dialog";
import { ErrorState } from "@/components/shared/error-state";
import {
  useListDocumentFolders,
  useUpdateDocumentFolder,
  useCreateDocumentFolder,
} from "@/lib/api/generated/documents/documents";
import type { DocumentFolderKind, ListDocumentFoldersItem } from "@/lib/api/generated/model";
import { applyProblemDetails } from "@/lib/api/problem";
import { folderSchema } from "../schemas";
import { useInvalidateDocuments } from "../hooks/use-invalidate-documents";
import { FeedPagination } from "@/components/shared/feed-pagination";
import { DeleteFolderDialog } from "./delete-document-dialogs";

type FolderProps = { kind: DocumentFolderKind };
function FolderForm({
  kind,
  item,
  close,
}: FolderProps & { item: ListDocumentFoldersItem | null; close: () => void }) {
  const form = useForm({
    resolver: zodResolver(folderSchema),
    defaultValues: { kind, name: item?.name ?? "", description: item?.description ?? "" },
  });
  const refresh = useInvalidateDocuments();
  const create = useCreateDocumentFolder(),
    update = useUpdateDocumentFolder();
  return (
    <FormDialog
      open
      onOpenChange={(open) => {
        if (!open) close();
      }}
      title={item ? "Edit folder" : "Add folder"}
      submitLabel={item ? "Save changes" : "Add folder"}
      form={form}
      onSubmit={async (data) => {
        try {
          if (item)
            await update.mutateAsync({
              id: item.id,
              data: { name: data.name, description: data.description },
            });
          else await create.mutateAsync({ data });
          await refresh();
          close();
        } catch (error) {
          applyProblemDetails(form, error);
        }
      }}
    >
      <Field variant="text" name="name" label="Folder name" required control={form.control} />
      <Field variant="textarea" name="description" label="Description" control={form.control} />
    </FormDialog>
  );
}
export function DocumentFolders({ kind }: FolderProps) {
  const [page, setPage] = useState(1);
  const [editing, setEditing] = useState<ListDocumentFoldersItem | null | undefined>();
  const [deleting, setDeleting] = useState<ListDocumentFoldersItem | null>(null);
  const query = useListDocumentFolders({ kind, page, pageSize: 10 });
  return (
    <section className="grid gap-3">
      <div className="flex items-center justify-between">
        <h2 className="font-semibold">Folders</h2>
        <Button variant="outline" onClick={() => setEditing(null)}>
          <AddCircleIcon aria-hidden />
          Add folder
        </Button>
      </div>
      {query.isError ? (
        <ErrorState variant="inline" error={query.error} onRetry={() => void query.refetch()} />
      ) : null}
      {query.data?.items.map((folder) => (
        <div
          key={folder.id}
          className="flex flex-wrap items-center justify-between gap-2 border-b pb-2"
        >
          <div className="min-w-0 wrap-anywhere">
            {folder.name} ({folder.itemCount})
            <p className="text-sm text-muted-foreground">{folder.description}</p>
          </div>
          <div>
            <Button
              variant="ghost"
              aria-label={"Edit " + folder.name}
              onClick={() => setEditing(folder)}
            >
              <PenIcon aria-hidden />
              Edit
            </Button>
            <Button
              variant="ghost"
              aria-label={"Delete " + folder.name}
              onClick={() => setDeleting(folder)}
            >
              <TrashBinTrashIcon aria-hidden />
              Delete
            </Button>
          </div>
        </div>
      ))}
      <FeedPagination
        page={page}
        pageSize={10}
        total={query.data?.total ?? 0}
        onPageChange={setPage}
      />
      {editing !== undefined ? (
        <FolderForm kind={kind} item={editing} close={() => setEditing(undefined)} />
      ) : null}
      {deleting ? <DeleteFolderDialog record={deleting} onClose={() => setDeleting(null)} /> : null}
    </section>
  );
}
