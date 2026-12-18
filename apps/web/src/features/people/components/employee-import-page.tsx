"use client";

import { CheckIcon } from "@solar-icons/react/linear/check";
import { CloseIcon } from "@solar-icons/react/linear/close";
import { FileIcon } from "@solar-icons/react/linear/file";
import { DownloadMinimalisticIcon } from "@solar-icons/react/linear/download-minimalistic";
import { UploadMinimalisticIcon } from "@solar-icons/react/linear/upload-minimalistic";
import { useRouter } from "next/navigation";
import { type ReactNode, useState } from "react";
import { EmptyState } from "@/components/shared/empty-state";
import { FigureStrip } from "@/components/shared/figure-strip";
import { FileUpload } from "@/components/shared/file-upload";
import { notify } from "@/components/shared/notify";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { SamplePicker } from "@/components/shared/sample-picker";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { cn } from "@/lib/utils";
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
    <div className="flex flex-col gap-1 text-sm">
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

// What each row of the file will do: its number in the file, the person, and the outcome with
// what is wrong or worth knowing. A list, so a phone reads it without scrolling sideways.
function PreviewRows({ preview }: { preview: PreviewEmployeeImportResponse }) {
  if (preview.rows.length === 0) {
    return <EmptyState icon={FileIcon} title="The file has no rows to import." />;
  }
  return (
    <ul aria-label="Rows of the file" className="flex flex-col divide-y rounded-lg border">
      {preview.rows.map((row) => (
        <li
          key={row.number}
          className="grid grid-cols-[1.5rem_minmax(0,1fr)] gap-x-3 gap-y-1 px-4 py-3 sm:grid-cols-[1.5rem_minmax(0,1fr)_minmax(0,1fr)]"
        >
          <span className="text-sm text-muted-foreground tabular-nums">{row.number}</span>
          <div className="flex min-w-0 flex-col text-sm">
            <span className="font-medium">{row.name ?? "Name not given"}</span>
            <span className="text-xs text-muted-foreground tabular-nums">
              {row.employeeNumber ?? "New person"}
            </span>
          </div>
          <div className="max-sm:col-start-2">
            <RowOutcome row={row} />
          </div>
        </li>
      ))}
    </ul>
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
    <div className="flex flex-col gap-3">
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
      {chosen === null ? null : (
        <p className="flex items-center gap-2 text-sm">
          <FileIcon aria-hidden className="size-4 text-muted-foreground" />
          {chosen}
        </p>
      )}
    </div>
  );
}

// One step of the import. The three really are a sequence, so each carries its number; a step
// that is done shows a tick in its place, and one that waits for the step before it is quiet.
function Step({
  number,
  title,
  state,
  children,
}: {
  number: number;
  title: string;
  state: "done" | "current" | "waiting";
  children?: ReactNode;
}) {
  return (
    <li>
      <Card className={cn("gap-4", state === "waiting" && "text-muted-foreground")}>
        <h2 className="flex items-center gap-3 text-base font-medium">
          <span
            aria-hidden
            className={cn(
              "flex size-7 shrink-0 items-center justify-center rounded-full border text-sm tabular-nums",
              state === "done" && "border-foreground bg-foreground text-background",
              state === "current" && "border-foreground",
            )}
          >
            {state === "done" ? <CheckIcon className="size-4" /> : number}
          </span>
          {title}
        </h2>
        {children}
      </Card>
    </li>
  );
}

// The last step's content: what the import adds up to, each row, and the two buttons.
function ImportReview({
  result,
  pending,
  onCancel,
  onImport,
}: {
  result: PreviewEmployeeImportResponse;
  pending: boolean;
  onCancel: () => void;
  onImport: () => void;
}) {
  return (
    <>
      <FigureStrip
        label="What the import will do"
        figures={[
          { label: "To add", value: result.toCreate },
          { label: "To update", value: result.toUpdate },
          { label: "With errors", value: result.withErrors },
        ]}
      />
      <PreviewRows preview={result} />
      <div className="grid grid-cols-2 gap-2 sm:flex sm:justify-end">
        <Button variant="outline" onClick={onCancel}>
          <CloseIcon aria-hidden />
          Cancel
        </Button>
        <Button
          pending={pending}
          disabled={result.withErrors > 0 || result.rows.length === 0}
          onClick={onImport}
        >
          <UploadMinimalisticIcon aria-hidden />
          Import
        </Button>
      </div>
    </>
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
      />
      <ol className="flex max-w-3xl flex-col gap-4">
        <Step number={1} title="Fill in the template" state={source === null ? "current" : "done"}>
          <p className="text-sm text-muted-foreground">
            One row per person, in the columns of the template. A row with an employee number
            updates that person; a row without one adds a new person.
          </p>
          <Button variant="outline" asChild className="sm:w-fit">
            <a href={getGetImportTemplateUrl()} download>
              <DownloadMinimalisticIcon aria-hidden />
              Download template
            </a>
          </Button>
        </Step>
        <Step number={2} title="Choose the file" state={result === null ? "current" : "done"}>
          <SourcePicker source={source} onPick={pick} />
          {preview.isPending && <p className="text-sm text-muted-foreground">Checking the file…</p>}
          {problems.length > 0 && (
            <ul role="alert" className="flex flex-col gap-1 text-sm text-danger-foreground">
              {problems.map((problem) => (
                <li key={problem}>{problem}</li>
              ))}
            </ul>
          )}
        </Step>
        <Step
          number={3}
          title="Check the rows, then import"
          state={result === null ? "waiting" : "current"}
        >
          {result !== null && (
            <ImportReview
              result={result}
              pending={commit.isPending}
              onCancel={() => router.push(routes.admin.employees)}
              onImport={() => void confirm()}
            />
          )}
        </Step>
      </ol>
    </Page>
  );
}
