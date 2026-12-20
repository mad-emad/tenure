"use client";
import { TrashBinTrashIcon } from "@solar-icons/react/linear/trash-bin-trash";
import { PenIcon } from "@solar-icons/react/linear/pen";
import { AddIcon } from "@solar-icons/react/linear/add";
import { FolderIcon } from "@solar-icons/react/linear/folder";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { PageSection } from "@/components/shared/section-card";
import { Button } from "@/components/ui/button";
import { IconButton } from "@/components/ui/icon-button";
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
    <PageSection
      title="Folders"
      action={
        <Button variant="outline" onClick={() => setEditing(null)}>
          <AddIcon aria-hidden />
          Add folder
        </Button>
      }
    >
      {query.isError ? (
        <ErrorState variant="inline" error={query.error} onRetry={() => void query.refetch()} />
      ) : null}
      {query.data === undefined || query.data.items.length === 0 ? null : (
        <ul className="grid grid-cols-1 gap-2 sm:grid-cols-2 xl:grid-cols-3">
          {query.data.items.map((folder) => (
            <li key={folder.id} className="flex min-w-0 items-center gap-3 rounded-xl bg-card p-4">
              <FolderIcon aria-hidden className="size-5 shrink-0 text-muted-foreground" />
              <div className="flex min-w-0 flex-1 flex-col wrap-anywhere">
                <span className="flex items-baseline gap-2 text-sm font-medium">
                  {folder.name}
                  <span className="font-normal text-muted-foreground tabular-nums">
                    {folder.itemCount}
                  </span>
                </span>
                {folder.description ? (
                  <p className="text-sm text-muted-foreground">{folder.description}</p>
                ) : null}
              </div>
              <div className="-me-2 flex shrink-0">
                <IconButton label={"Edit " + folder.name} onClick={() => setEditing(folder)}>
                  <PenIcon aria-hidden />
                </IconButton>
                <IconButton label={"Delete " + folder.name} onClick={() => setDeleting(folder)}>
                  <TrashBinTrashIcon aria-hidden />
                </IconButton>
              </div>
            </li>
          ))}
        </ul>
      )}
      {/* Only with a total: a pager drawn during a load would clamp the page back to 1. */}
      {query.data ? (
        <FeedPagination page={page} pageSize={10} total={query.data.total} onPageChange={setPage} />
      ) : null}
      {editing !== undefined ? (
        <FolderForm kind={kind} item={editing} close={() => setEditing(undefined)} />
      ) : null}
      {deleting ? <DeleteFolderDialog record={deleting} onClose={() => setDeleting(null)} /> : null}
    </PageSection>
  );
}
