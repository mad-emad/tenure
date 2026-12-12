"use client";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { Button } from "@/components/ui/button";
import { Field } from "@/components/shared/field";
import { FormDialog } from "@/components/shared/form-dialog";
import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { ErrorState } from "@/components/shared/error-state";
import {
  useListDocumentFolders,
  useUpdateDocumentFolder,
  useDeleteDocumentFolder,
  useCreateDocumentFolder,
} from "@/lib/api/generated/documents/documents";
import type { DocumentFolderKind, ListDocumentFoldersItem } from "@/lib/api/generated/model";
import { applyProblemDetails } from "@/lib/api/problem";
import { folderSchema } from "../schemas";
import { useInvalidateDocuments } from "../hooks/use-invalidate-documents";
import { FeedPagination } from "@/components/shared/feed-pagination";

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
  const refresh = useInvalidateDocuments();
  const remove = useDeleteDocumentFolder();
  return (
    <section className="grid gap-3">
      <div className="flex items-center justify-between">
        <h2 className="font-semibold">Folders</h2>
        <Button variant="outline" onClick={() => setEditing(null)}>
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
              size="sm"
              variant="ghost"
              aria-label={"Edit " + folder.name}
              onClick={() => setEditing(folder)}
            >
              Edit
            </Button>
            <Button
              size="sm"
              variant="ghost"
              aria-label={"Delete " + folder.name}
              onClick={() => setDeleting(folder)}
            >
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
      {deleting ? (
        <ConfirmDialog
          open
          onOpenChange={(open) => {
            if (!open) setDeleting(null);
          }}
          title={"Delete " + deleting.name + "?"}
          description="Only empty folders can be deleted."
          confirmLabel="Delete folder"
          destructive
          onConfirm={async () => {
            await remove.mutateAsync({ id: deleting.id });
            await refresh();
          }}
        />
      ) : null}
    </section>
  );
}
