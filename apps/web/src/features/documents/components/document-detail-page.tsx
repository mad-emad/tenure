"use client";
import { TrashBinTrashIcon } from "@solar-icons/react/linear/trash-bin-trash";
import { ShieldCheckIcon } from "@solar-icons/react/linear/shield-check";
import { CloseCircleIcon } from "@solar-icons/react/linear/close-circle";
import { useState } from "react";
import { useRouter } from "next/navigation";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { ErrorState } from "@/components/shared/error-state";
import { CardSkeleton } from "@/components/shared/skeletons";
import { Field } from "@/components/shared/field";
import { FormDialog } from "@/components/shared/form-dialog";
import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { DateText } from "@/components/shared/format";
import { StatusBadge } from "@/components/shared/status-badge";
import { Card } from "@/components/ui/card";
import { Button } from "@/components/ui/button";
import {
  useGetEmployeeDocument,
  useVerifyEmployeeDocument,
  useRejectEmployeeDocument,
  useDeleteEmployeeDocument,
} from "@/lib/api/generated/documents/documents";
import type { GetEmployeeDocumentResponse } from "@/lib/api/generated/model";
import { applyProblemDetails, refreshOnStateChanged } from "@/lib/api/problem";
import { routes } from "@/lib/routes";
import { useSession } from "@/lib/session/session-provider";
import { rejectSchema } from "../schemas";
import { useInvalidateDocuments } from "../hooks/use-invalidate-documents";
import { Expiry } from "./documents-profile-tab";

function useActions(doc: GetEmployeeDocumentResponse) {
  const [dialog, setDialog] = useState<"verify" | "reject" | "delete" | null>(null);
  const { user } = useSession();
  const form = useForm({ resolver: zodResolver(rejectSchema), defaultValues: { reason: "" } });
  const refresh = useInvalidateDocuments(doc.id);
  const refreshLists = useInvalidateDocuments();
  const router = useRouter();
  const verify = useVerifyEmployeeDocument(),
    reject = useRejectEmployeeDocument(),
    remove = useDeleteEmployeeDocument();
  const deleting = dialog === "delete";
  const close = (open: boolean) => {
    if (!open) {
      form.reset();
      setDialog(null);
    }
  };
  async function confirm() {
    try {
      if (deleting) {
        await remove.mutateAsync({ id: doc.id });
        await refreshLists();
        router.replace(
          doc.employeeId === user.employeeId ? routes.documents : routes.admin.documents,
        );
      } else {
        await verify.mutateAsync({ id: doc.id });
        await refresh();
      }
    } catch (error) {
      refreshOnStateChanged(error, refresh);
      throw error;
    }
  }
  return { dialog, setDialog, close, form, confirm, deleting, refresh, reject };
}
function Actions({ doc }: { doc: GetEmployeeDocumentResponse }) {
  const { dialog, setDialog, close, form, confirm, deleting, refresh, reject } = useActions(doc);
  return (
    <div className="flex flex-wrap gap-3">
      {doc.canDecide ? (
        <>
          <Button onClick={() => setDialog("verify")}>
            <ShieldCheckIcon aria-hidden />
            Verify
          </Button>
          <Button variant="outline" onClick={() => setDialog("reject")}>
            <CloseCircleIcon aria-hidden />
            Reject
          </Button>
        </>
      ) : null}
      {doc.canDelete ? (
        <Button variant="destructive" onClick={() => setDialog("delete")}>
          <TrashBinTrashIcon aria-hidden />
          Delete document
        </Button>
      ) : null}
      <ConfirmDialog
        open={deleting || dialog === "verify"}
        onOpenChange={close}
        title={(deleting ? "Delete " : "Verify ") + doc.typeName + "?"}
        description={
          deleting
            ? "The file and all field values will be permanently deleted."
            : "This decision is final."
        }
        destructive={deleting}
        confirmLabel={deleting ? "Delete document" : "Verify document"}
        onConfirm={confirm}
      />
      <FormDialog
        open={dialog === "reject"}
        onOpenChange={close}
        title="Reject document"
        form={form}
        submitLabel="Reject document"
        onSubmit={async (data) => {
          try {
            await reject.mutateAsync({ id: doc.id, data });
            await refresh();
            close(false);
          } catch (error) {
            refreshOnStateChanged(error, refresh);
            applyProblemDetails(form, error);
          }
        }}
      >
        <Field variant="textarea" name="reason" control={form.control} label="Reason" required />
      </FormDialog>
    </div>
  );
}
export function DocumentDetailPage({ id }: { id: string }) {
  const query = useGetEmployeeDocument(id);
  if (query.isPending) return <CardSkeleton />;
  if (query.isError) return <ErrorState error={query.error} onRetry={() => void query.refetch()} />;
  const doc = query.data;
  return (
    <Page>
      <PageHeader title={doc.typeName} description={doc.employeeName} />
      <Card className="wrap-anywhere">
        <div className="flex flex-wrap gap-3">
          <StatusBadge status={doc.status} />
          <Expiry state={doc.expiry} />
        </div>
        <p>
          Uploaded <DateText value={doc.createdAt} show="dateTime" />
        </p>
        {doc.expiresOn ? (
          <p>
            Expiry · <DateText value={doc.expiresOn} />
          </p>
        ) : null}
        {doc.decidedAt ? (
          <p>
            {doc.decidedBy ?? "Verified automatically"} ·{" "}
            <DateText value={doc.decidedAt} show="dateTime" />
          </p>
        ) : null}
        {doc.rejectionReason ? <p>{doc.rejectionReason}</p> : null}
        <dl>
          {doc.fields.map((field) => (
            <div key={field.id}>
              <dt className="text-muted-foreground">{field.name}</dt>
              <dd>
                {field.fieldType === "date" && field.value ? (
                  <DateText value={field.value} />
                ) : (
                  field.value
                )}
              </dd>
            </div>
          ))}
        </dl>
        {doc.file ? (
          <a href={doc.file.url} className="underline" download={doc.file.name}>
            {doc.file.name}
          </a>
        ) : null}
        <Actions doc={doc} />
      </Card>
    </Page>
  );
}
