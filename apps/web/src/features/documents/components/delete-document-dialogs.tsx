"use client";
import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { notify } from "@/components/shared/notify";
import {
  useDeleteDocumentFolder,
  useDeleteDocumentType,
  useDeleteOrganizationDocument,
} from "@/lib/api/generated/documents/documents";
import { problemMessage } from "@/lib/api/problem";
import { useInvalidateDocuments } from "../hooks/use-invalidate-documents";

type Named = { id: string; name: string };
type DeleteProps = { record: Named; onClose: () => void };

// Every delete here removes a named record for good, so it asks for the name (X-33, UI-29) and
// keeps an in-use refusal in the dialog as a sentence naming the record (X-32).
function DeleteNamedDialog({
  record,
  onClose,
  noun,
  description,
  mutation,
  done,
}: DeleteProps & {
  noun: "folder" | "document type" | "document";
  description: string;
  mutation: {
    mutateAsync: (variables: { id: string }) => Promise<unknown>;
    reset: () => void;
    isPending: boolean;
    isError: boolean;
    error: unknown;
  };
  done: string;
}) {
  const refresh = useInvalidateDocuments();
  return (
    <ConfirmDialog
      open
      variant="typed"
      recordName={record.name}
      onOpenChange={(open) => {
        mutation.reset();
        if (!open) onClose();
      }}
      title={`Delete ${noun} ${record.name}?`}
      description={description}
      confirmLabel={`Delete ${noun}`}
      pending={mutation.isPending}
      error={mutation.isError ? problemMessage(mutation.error, noun) : undefined}
      onConfirm={async () => {
        await mutation.mutateAsync({ id: record.id });
        await refresh();
        notify.success(done);
      }}
    />
  );
}

export function DeleteFolderDialog(props: DeleteProps) {
  const mutation = useDeleteDocumentFolder();
  return (
    <DeleteNamedDialog
      {...props}
      noun="folder"
      description="Only an empty folder can be deleted. This cannot be undone."
      mutation={mutation}
      done="Folder deleted."
    />
  );
}

export function DeleteDocumentTypeDialog(props: DeleteProps) {
  const mutation = useDeleteDocumentType();
  return (
    <DeleteNamedDialog
      {...props}
      noun="document type"
      description="A type with uploaded documents cannot be deleted. This cannot be undone."
      mutation={mutation}
      done="Document type deleted."
    />
  );
}

export function DeleteLibraryDocumentDialog(props: DeleteProps) {
  const mutation = useDeleteOrganizationDocument();
  return (
    <DeleteNamedDialog
      {...props}
      noun="document"
      description="The document and all its files will be permanently deleted."
      mutation={mutation}
      done="Document deleted."
    />
  );
}
