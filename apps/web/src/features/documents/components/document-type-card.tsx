"use client";
import { DocumentTextIcon } from "@solar-icons/react/linear/document-text";
import { UploadIcon } from "@solar-icons/react/linear/upload";
import Link from "next/link";
import { useId, useState } from "react";
import { DateText } from "@/components/shared/format";
import { MoreButton, RowList, rowClasses } from "@/components/shared/section-card";
import { StatusBadge } from "@/components/shared/status-badge";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { linkClasses } from "@/components/ui/focus";
import type { DocumentTypeResponse, ListMyDocumentsItem } from "@/lib/api/generated/model";
import { formatCount } from "@/lib/format";
import { routes } from "@/lib/routes";
import { cn } from "@/lib/utils";
import { Expiry, type Owner, UploadDialog } from "./upload-dialog";

// What a type's state looks like on its tile: required and outstanding, waiting, verified, or
// simply not uploaded.
const tiles = {
  required: "bg-danger-subtle text-danger-foreground",
  waiting: "bg-warning-subtle text-warning-foreground",
  verified: "bg-success-subtle text-success-foreground",
  missing: "bg-muted text-muted-foreground",
} as const;

function tileOf(item: ListMyDocumentsItem): keyof typeof tiles {
  if (item.state === "missing") {
    return item.required ? "required" : "missing";
  }
  return item.state;
}

// Every upload of the type, newest first, each a link to its own page. A single upload's status
// is the type's own, which the row already shows.
function History({ id, entries }: { id: string; entries: ListMyDocumentsItem["history"] }) {
  return (
    <div id={id} className="sm:ps-13">
      <RowList label="Uploads">
        {entries.map((entry) => (
          <li key={entry.id} className={cn(rowClasses, "items-center")}>
            <Link href={routes.document(entry.id)} className={cn(linkClasses, "font-normal")}>
              <DateText value={entry.createdAt} show="dateTime" />
            </Link>
            <StatusBadge status={entry.status} />
          </li>
        ))}
      </RowList>
    </div>
  );
}

function TypeState({ item }: { item: ListMyDocumentsItem }) {
  if (item.state !== "missing") {
    return <StatusBadge status={item.state} />;
  }
  return item.required ? (
    <Badge variant="outline">Required</Badge>
  ) : (
    <Badge variant="secondary">Not uploaded</Badge>
  );
}

// Where the type stands, on one line: its state, the newest upload as a link to it, and how long
// that upload is valid.
function Standing({ item }: { item: ListMyDocumentsItem }) {
  const latest = item.history[0];
  return (
    <div className="flex flex-wrap items-center gap-x-3 gap-y-1 text-sm text-muted-foreground">
      <TypeState item={item} />
      <Expiry state={item.expiry} />
      {latest === undefined ? null : (
        <Link href={routes.document(latest.id)} className={cn(linkClasses, "font-normal")}>
          <DateText value={latest.createdAt} />
        </Link>
      )}
      {latest?.expiresOn ? (
        <span>
          {item.expiry === "expired" ? "Expired " : "Valid through "}
          <span className="text-foreground">
            <DateText value={latest.expiresOn} />
          </span>
        </span>
      ) : null}
    </div>
  );
}

// One document type that applies to the person (DOC-34), as one row of the list: what it is,
// where it stands and the upload button, in the same three places on every row, so the names, the
// states and the buttons each line up down the list. Under `lg` the state moves under the name,
// and on a phone the button takes the row's width. Why the last upload was rejected and the
// earlier uploads open under the row.
export function TypeRow({
  item,
  type,
  employeeId,
}: Owner & { item: ListMyDocumentsItem; type: DocumentTypeResponse | undefined }) {
  const [open, setOpen] = useState(false);
  const [history, setHistory] = useState(false);
  const historyId = useId();
  const tile = tileOf(item);
  const rejection = item.history[0]?.rejectionReason;
  return (
    <li className="flex flex-col gap-3 py-4 wrap-anywhere first:pt-0 last:pb-0">
      <div className="grid items-center gap-x-4 gap-y-3 sm:grid-cols-[minmax(0,1fr)_7rem] lg:grid-cols-[minmax(0,5fr)_minmax(0,6fr)_7rem]">
        <div className="flex min-w-0 items-center gap-3">
          <span
            aria-hidden
            className={cn("grid size-10 shrink-0 place-items-center rounded-lg", tiles[tile])}
          >
            <DocumentTextIcon className="size-5" />
          </span>
          <div className="flex min-w-0 flex-col gap-0.5">
            <h3 className="text-base font-semibold">{item.typeName}</h3>
            <p className="text-sm text-muted-foreground">{item.folderName}</p>
          </div>
        </div>
        <div className="sm:col-start-1 sm:row-start-2 sm:ps-13 lg:col-start-2 lg:row-start-1 lg:ps-0">
          <Standing item={item} />
        </div>
        {item.canUpload && type ? (
          <Button
            variant={tile === "required" ? "default" : "outline"}
            className="w-full sm:col-start-2 sm:row-span-2 sm:row-start-1 lg:col-start-3 lg:row-span-1"
            onClick={() => setOpen(true)}
          >
            <UploadIcon aria-hidden />
            {item.history.length > 0 ? "Replace" : "Upload"}
          </Button>
        ) : null}
      </div>
      {rejection ? (
        <p className="rounded-lg bg-background p-4 text-sm sm:ms-13">
          <span className="text-muted-foreground">Why it was rejected: </span>
          {rejection}
        </p>
      ) : null}
      {item.history.length > 1 ? (
        <div className="flex flex-col gap-2">
          <div className="sm:ps-13">
            <MoreButton
              aria-expanded={history}
              aria-controls={historyId}
              onClick={() => setHistory((shown) => !shown)}
            >
              {history
                ? "Hide uploads"
                : `Show all ${formatCount(item.history.length, "upload", "uploads")}`}
            </MoreButton>
          </div>
          {history ? <History id={historyId} entries={item.history} /> : null}
        </div>
      ) : null}
      {open && type ? (
        <UploadDialog type={type} employeeId={employeeId} close={() => setOpen(false)} />
      ) : null}
    </li>
  );
}
