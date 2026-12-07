"use client";

import { DownloadIcon } from "lucide-react";
import { useRouter } from "next/navigation";
import { type ChangeEvent, useId, useState } from "react";
import { EmptyState } from "@/components/shared/empty-state";
import { notify } from "@/components/shared/notify";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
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
import { importProblems, workbookProblem, xlsxType } from "../import-file";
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
    return <EmptyState title="The file has no rows to import." />;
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

function SourcePicker({ onPick }: { onPick: (source: Source | null) => void }) {
  const demo = useSession().organization.isDemo;
  const inputId = useId();
  const [problem, setProblem] = useState<string | null>(null);
  function choose(event: ChangeEvent<HTMLInputElement>) {
    const file = event.target.files?.[0] ?? null;
    const found = file === null ? null : workbookProblem(file);
    setProblem(found);
    onPick(file === null || found !== null ? null : { file });
  }
  if (demo) {
    return (
      <div className="flex flex-col gap-2">
        <p className="text-sm text-muted-foreground">
          A demo organization imports the sample file new-hires.xlsx: five new people in two
          departments.
        </p>
        <Button variant="outline" className="w-fit" onClick={() => onPick({ sampleKey })}>
          Use the sample file
        </Button>
      </div>
    );
  }
  return (
    <div className="flex flex-col gap-2">
      <label htmlFor={inputId} className="text-sm font-medium">
        Workbook
      </label>
      <Input id={inputId} type="file" accept={`.xlsx,${xlsxType}`} onChange={choose} />
      <p className="text-xs text-muted-foreground">An Excel workbook (.xlsx), up to 2 MB.</p>
      {problem === null ? null : (
        <p role="alert" className="text-sm text-danger-foreground">
          {problem}
        </p>
      )}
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

  function pick(next: Source | null) {
    setSource(next);
    setProblems([]);
    preview.reset();
    if (next !== null) {
      preview.mutate({ data: next }, { onError: (error) => setProblems([problemMessage(error)]) });
    }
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
              <DownloadIcon aria-hidden />
              Download template
            </a>
          </Button>
        }
      />
      <Card className="gap-4 p-4 md:p-6">
        <SourcePicker onPick={pick} />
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
        <Card className="gap-4 p-4 md:p-6">
          <p className="text-sm">
            {result.toCreate} to add, {result.toUpdate} to update, {result.withErrors} with errors.
          </p>
          <PreviewTable preview={result} />
          <div className="flex flex-col-reverse gap-2 sm:flex-row sm:justify-end">
            <Button variant="outline" onClick={() => router.push(routes.admin.employees)}>
              Cancel
            </Button>
            <Button
              pending={commit.isPending}
              disabled={result.withErrors > 0 || result.rows.length === 0}
              onClick={() => void confirm()}
            >
              Import
            </Button>
          </div>
        </Card>
      )}
    </Page>
  );
}
