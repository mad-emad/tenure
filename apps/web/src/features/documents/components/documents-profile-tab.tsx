"use client";
import { UploadIcon } from "@solar-icons/react/linear/upload";
import { DocumentTextIcon } from "@solar-icons/react/linear/document-text";
import Link from "next/link";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { EmptyState } from "@/components/shared/empty-state";
import { ErrorState } from "@/components/shared/error-state";
import { CardSkeleton } from "@/components/shared/skeletons";
import { Field } from "@/components/shared/field";
import { FormDialog } from "@/components/shared/form-dialog";
import { DateField } from "@/components/shared/date-fields";
import { DateText } from "@/components/shared/format";
import { StatusBadge } from "@/components/shared/status-badge";
import { notify } from "@/components/shared/notify";
import { Card } from "@/components/ui/card";
import { Button } from "@/components/ui/button";
import {
  useListMyDocuments,
  useUploadEmployeeDocument,
  useListDocumentTypeOptions,
} from "@/lib/api/generated/documents/documents";
import type {
  DocumentTypeResponse,
  ListMyDocumentsItem,
  DocumentsRulesExpiryState,
} from "@/lib/api/generated/model";
import { applyProblemDetails, refreshOnStateChanged } from "@/lib/api/problem";
import { routes } from "@/lib/routes";
import {
  documentSamples,
  type UploadFormInput,
  type UploadFormOutput,
  uploadSchema,
} from "../schemas";
import { useInvalidateDocuments } from "../hooks/use-invalidate-documents";
import { FileChoice, useFileChoice } from "./file-choice";

type Owner = { employeeId?: string | undefined };
export function UploadDialog({
  type,
  employeeId,
  close,
}: Owner & { type: DocumentTypeResponse; close: () => void }) {
  const form = useForm<UploadFormInput, unknown, UploadFormOutput>({
    resolver: zodResolver(uploadSchema(type)),
    defaultValues: {
      expiresOn: null,
      fieldValues: type.fields.map((field) => ({
        documentTypeFieldId: field.id,
        value: field.fieldType === "date" ? null : "",
      })),
    },
  });
  const choice = useFileChoice();
  const mutation = useUploadEmployeeDocument();
  const refresh = useInvalidateDocuments();
  return (
    <FormDialog
      open
      onOpenChange={(open) => {
        if (!open) close();
      }}
      form={form}
      title={"Upload " + type.name}
      description={type.description}
      submitLabel="Upload document"
      onSubmit={async (values) => {
        if (!choice.valid(type.requiresFile)) return;
        try {
          await mutation.mutateAsync({
            data: {
              documentTypeId: type.id,
              ...(employeeId ? { employeeId } : {}),
              ...(values.expiresOn ? { expiresOn: values.expiresOn } : {}),
              fieldValues: JSON.stringify(values.fieldValues),
              ...choice.data,
            },
          });
          await refresh();
          notify.success("Document uploaded.");
          close();
        } catch (error) {
          refreshOnStateChanged(error, refresh);
          applyProblemDetails(form, error);
        }
      }}
    >
      {type.hasExpiry ? (
        <DateField label="Expiry date" name="expiresOn" control={form.control} required />
      ) : null}
      {type.fields.map((field, index) =>
        field.fieldType === "date" ? (
          <DateField
            key={field.id}
            name={`fieldValues.${index}.value`}
            control={form.control}
            label={field.name}
            required={field.isMandatory}
          />
        ) : (
          <Field
            key={field.id}
            variant="text"
            name={`fieldValues.${index}.value`}
            control={form.control}
            label={field.name}
            required={field.isMandatory}
            hint={
              field.fieldType === "number" ? "Use a period as the decimal separator." : undefined
            }
          />
        ),
      )}
      <FileChoice choice={choice} required={type.requiresFile} samples={documentSamples} />
    </FormDialog>
  );
}
export function Expiry({ state }: { state: DocumentsRulesExpiryState }) {
  if (state === "expired") return <StatusBadge status="expired" />;
  if (state === "expiring") return <StatusBadge status="expiringSoon" />;
  return null;
}
function TypeCard({
  item,
  type,
  employeeId,
}: Owner & { item: ListMyDocumentsItem; type: DocumentTypeResponse | undefined }) {
  const [open, setOpen] = useState(false);
  const latest = item.history[0];
  return (
    <Card className="wrap-anywhere">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h3 className="font-semibold">{item.typeName}</h3>
        {item.canUpload && type ? (
          <Button variant="outline" onClick={() => setOpen(true)}>
            <UploadIcon aria-hidden />
            {latest ? "Replace" : "Upload"}
          </Button>
        ) : null}
      </div>
      <div className="flex flex-wrap items-center gap-3 text-sm">
        <span>{item.folderName}</span>
        {item.state === "missing" ? (
          <strong>{item.required ? "Required" : "Missing"}</strong>
        ) : (
          <StatusBadge status={item.state} />
        )}
        <Expiry state={item.expiry} />
        {latest?.expiresOn ? (
          <span>
            Expiry · <DateText value={latest.expiresOn} />
          </span>
        ) : null}
      </div>
      {latest?.rejectionReason ? <p>{latest.rejectionReason}</p> : null}
      {item.history.map((entry) => (
        <Link
          key={entry.id}
          href={routes.document(entry.id)}
          className="flex flex-wrap items-center gap-2 text-sm underline"
        >
          <DateText value={entry.createdAt} show="dateTime" />
          <StatusBadge status={entry.status} />
        </Link>
      ))}
      {open && type ? (
        <UploadDialog type={type} employeeId={employeeId} close={() => setOpen(false)} />
      ) : null}
    </Card>
  );
}
export function DocumentsProfileTab({ employeeId }: Owner) {
  const query = useListMyDocuments(employeeId ? { employeeId } : undefined);
  const types = useListDocumentTypeOptions();
  if (query.isPending || types.isPending) return <CardSkeleton />;
  if (query.isError || types.isError)
    return (
      <ErrorState
        error={query.error ?? types.error}
        onRetry={() => {
          void query.refetch();
          void types.refetch();
        }}
      />
    );
  if (!query.data.length)
    return <EmptyState icon={DocumentTextIcon} title="No document types have been added yet." />;
  const byId = new Map(types.data.map((type) => [type.id, type]));
  return (
    <div className="grid gap-4 lg:grid-cols-2">
      {query.data.map((item) => (
        <TypeCard
          key={item.documentTypeId}
          employeeId={employeeId}
          item={item}
          type={byId.get(item.documentTypeId)}
        />
      ))}
    </div>
  );
}
