"use client";
import { DocumentTextIcon } from "@solar-icons/react/linear/document-text";
import { UploadIcon } from "@solar-icons/react/linear/upload";
import Link from "next/link";
import { useState } from "react";
import { DateText } from "@/components/shared/format";
import { CardSection, MoreButton, RowList, rowClasses } from "@/components/shared/section-card";
import { StatusBadge } from "@/components/shared/status-badge";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { linkClasses } from "@/components/ui/focus";
import type { DocumentTypeResponse, ListMyDocumentsItem } from "@/lib/api/generated/model";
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

/** Earlier uploads past this many fold behind "Show all". */
const historyShown = 3;

// A single upload's status is the type's own, which the card already shows beside its name.
function History({ entries }: { entries: ListMyDocumentsItem["history"] }) {
  const [all, setAll] = useState(false);
  const shown = all ? entries : entries.slice(0, historyShown);
  return (
    <CardSection label="Uploads">
      <RowList>
        {shown.map((entry) => (
          <li key={entry.id} className={cn(rowClasses, "items-center")}>
            <Link href={routes.document(entry.id)} className={cn(linkClasses, "font-normal")}>
              <DateText value={entry.createdAt} show="dateTime" />
            </Link>
            {entries.length > 1 ? <StatusBadge status={entry.status} /> : null}
          </li>
        ))}
      </RowList>
      {entries.length > historyShown && !all ? (
        <MoreButton onClick={() => setAll(true)}>Show all {entries.length}</MoreButton>
      ) : null}
    </CardSection>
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

// What the newest upload says under the title: how long it is valid, and why it was rejected.
function LatestNotes({ item }: { item: ListMyDocumentsItem }) {
  const latest = item.history[0];
  if (latest === undefined) {
    return null;
  }
  return (
    <>
      {latest.expiresOn ? (
        <p className="text-sm text-muted-foreground">
          {item.expiry === "expired" ? "Expired on " : "Valid through "}
          <span className="text-foreground">
            <DateText value={latest.expiresOn} />
          </span>
        </p>
      ) : null}
      {latest.rejectionReason ? (
        <p className="rounded-lg bg-background p-4 text-sm">
          <span className="text-muted-foreground">Why it was rejected: </span>
          {latest.rejectionReason}
        </p>
      ) : null}
    </>
  );
}

// One document type that applies to the person (DOC-34): what it is and where it stands, the
// upload button, why the last one was rejected, and the uploads so far. The button sits beside
// the title from `sm` and under the card's content on a phone, where the title needs the width.
export function TypeCard({
  item,
  type,
  employeeId,
}: Owner & { item: ListMyDocumentsItem; type: DocumentTypeResponse | undefined }) {
  const [open, setOpen] = useState(false);
  const tile = tileOf(item);
  const upload = (className: string) =>
    item.canUpload && type ? (
      <Button
        variant={tile === "required" ? "default" : "outline"}
        className={className}
        onClick={() => setOpen(true)}
      >
        <UploadIcon aria-hidden />
        {item.history.length > 0 ? "Replace" : "Upload"}
      </Button>
    ) : null;
  return (
    <Card className="wrap-anywhere">
      <div className="flex items-start gap-3">
        <span
          aria-hidden
          className={cn("grid size-10 shrink-0 place-items-center rounded-lg", tiles[tile])}
        >
          <DocumentTextIcon className="size-5" />
        </span>
        <div className="flex min-w-0 flex-1 flex-col gap-1">
          <h3 className="text-base font-semibold">{item.typeName}</h3>
          <div className="flex flex-wrap items-center gap-2 text-sm text-muted-foreground">
            <span>{item.folderName}</span>
            <TypeState item={item} />
            <Expiry state={item.expiry} />
          </div>
        </div>
        {upload("max-sm:hidden")}
      </div>
      <LatestNotes item={item} />
      {item.history.length === 0 ? null : <History entries={item.history} />}
      {upload("sm:hidden")}
      {open && type ? (
        <UploadDialog type={type} employeeId={employeeId} close={() => setOpen(false)} />
      ) : null}
    </Card>
  );
}
