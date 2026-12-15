"use client";

import { ImportIcon } from "@solar-icons/react/linear/import";
import { CloseCircleIcon } from "@solar-icons/react/linear/close-circle";
import { FileIcon } from "@solar-icons/react/linear/file";
import { DownloadMinimalisticIcon } from "@solar-icons/react/linear/download-minimalistic";
import { useRouter } from "next/navigation";
import { useState } from "react";
import { EmptyState } from "@/components/shared/empty-state";
import { FileUpload } from "@/components/shared/file-upload";
import { notify } from "@/components/shared/notify";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { SamplePicker } from "@/components/shared/sample-picker";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import type {
  PreviewEmployeeImportResponse,
  PreviewEmployeeImportRow,
} from "@/lib/api/generated/model";
import {
  getGetImportTemplateUrl,
  useCommitEmployeeImport,
  usePreviewEmployeeImport,
} from "@/lib/api/generated/people/people";
import { problemMessage } from "@/lib/api/problem";
import { routes } from "@/lib/routes";
import { useSession } from "@/lib/session/session-provider";
import { useInvalidatePeople } from "../hooks/use-invalidate-people";
import { importProblems } from "../import-file";
import { importActionLabels } from "../labels";

/** The one sample a demo organization imports (DEMO-45). */
const sampleKey = "sample/new-hires.xlsx";

type Source = { file: File } | { sampleKey: string };

function RowOutcome({ row }: { row: PreviewEmployeeImportRow }) {
  const issues = [
    ...row.errors.map((issue) => ({ ...issue, kind: "error" })),
    ...row.warnings.map((issue) => ({ ...issue, kind: "warning" })),
  ];
  return (
    <div className="flex flex-col gap-1">
      <span className={row.action === "error" ? "font-medium text-danger-foreground" : undefined}>
        {row.action === "update" && row.employeeNumber !== null
          ? `${importActionLabels.update} ${row.employeeNumber}`
          : importActionLabels[row.action]}
      </span>
      {issues.length > 0 && (
        <ul className="flex flex-col gap-1 text-xs text-muted-foreground">
          {issues.map((issue) => (
            <li key={`${issue.kind}-${issue.column}-${issue.message}`}>
              {issue.kind === "warning" ? "Note: " : ""}
              {issue.column === "" ? "" : `${issue.column}: `}
              {issue.message}
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

function PreviewTable({ preview }: { preview: PreviewEmployeeImportResponse }) {
  if (preview.rows.length === 0) {
    return <EmptyState icon={FileIcon} title="The file has no rows to import." />;
  }
  return (
    <Table>
      <TableHeader>
        <TableRow>
          <TableHead>Row</TableHead>
          <TableHead>Name</TableHead>
          <TableHead>Employee number</TableHead>
          <TableHead>Outcome</TableHead>
        </TableRow>
      </TableHeader>
      <TableBody>
        {preview.rows.map((row) => (
          <TableRow key={row.number}>
            <TableCell className="tabular-nums">{row.number}</TableCell>
            <TableCell>{row.name ?? "Not given"}</TableCell>
            <TableCell>{row.employeeNumber ?? "New"}</TableCell>
            <TableCell>
              <RowOutcome row={row} />
            </TableCell>
          </TableRow>
        ))}
      </TableBody>
    </Table>
  );
}

// The workbook to import: a file, or in a demo organization the built-in sample (DEMO-43, DEMO-45).
function SourcePicker({
  source,
  onPick,
}: {
  source: Source | null;
  onPick: (source: Source) => void;
}) {
  const demo = useSession().organization.isDemo;
  const chosen = source === null ? null : "file" in source ? source.file.name : "new-hires.xlsx";
  return (
    <div className="flex flex-col gap-2">
      {demo ? (
        <SamplePicker
          description="A demo organization imports this sample: five new people in two departments."
          samples={[{ key: sampleKey, label: "new-hires.xlsx" }]}
          onPick={(key) => onPick({ sampleKey: key })}
        />
      ) : (
        <FileUpload
          kind="xlsx"
          label="Choose workbook"
          remaining={1}
          onUpload={(file) => {
            onPick({ file });
            return Promise.resolve();
          }}
        />
      )}
      {chosen === null ? null : <p className="text-sm">Chosen: {chosen}</p>}
    </div>
  );
}

// Employee import (02-rules/people.md PPL-50, PPL-51): choose a workbook, preview what each row
// will do, then import the same file; the API parses and checks it both times.
export function EmployeeImportPage() {
  const router = useRouter();
  const invalidate = useInvalidatePeople();
  const preview = usePreviewEmployeeImport();
  const commit = useCommitEmployeeImport({ mutation: { onSuccess: invalidate } });
  const [source, setSource] = useState<Source | null>(null);
  const [problems, setProblems] = useState<string[]>([]);
  const result = preview.data ?? null;

  function pick(next: Source) {
    setSource(next);
    setProblems([]);
    preview.reset();
    preview.mutate({ data: next }, { onError: (error) => setProblems([problemMessage(error)]) });
  }
  async function confirm() {
    if (source === null) {
      return;
    }
    try {
      const done = await commit.mutateAsync({ data: source });
      notify.success(`${String(done.created)} added, ${String(done.updated)} updated.`);
      router.push(routes.admin.employees);
    } catch (error) {
      setProblems(importProblems(error));
    }
  }

  return (
    <Page>
      <PageHeader
        title="Import people"
        description="People added by import are Invited; invite them from the people list."
        actions={
          <Button variant="outline" asChild>
            <a href={getGetImportTemplateUrl()} download>
              <DownloadMinimalisticIcon aria-hidden />
              Download template
            </a>
          </Button>
        }
      />
      <Card>
        <SourcePicker source={source} onPick={pick} />
        {preview.isPending && <p className="text-sm text-muted-foreground">Checking the file…</p>}
        {problems.length > 0 && (
          <ul role="alert" className="flex flex-col gap-1 text-sm text-danger-foreground">
            {problems.map((problem) => (
              <li key={problem}>{problem}</li>
            ))}
          </ul>
        )}
      </Card>
      {result !== null && (
        <Card>
          <p className="text-sm">
            {result.toCreate} to add, {result.toUpdate} to update, {result.withErrors} with errors.
          </p>
          <PreviewTable preview={result} />
          <div className="flex flex-col-reverse gap-2 sm:flex-row sm:justify-end">
            <Button variant="outline" onClick={() => router.push(routes.admin.employees)}>
              <CloseCircleIcon aria-hidden />
              Cancel
            </Button>
            <Button
              pending={commit.isPending}
              disabled={result.withErrors > 0 || result.rows.length === 0}
              onClick={() => void confirm()}
            >
              <ImportIcon aria-hidden />
              Import
            </Button>
          </div>
        </Card>
      )}
    </Page>
  );
}
