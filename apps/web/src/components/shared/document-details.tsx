import type { ReactNode } from "react";
import { DateText } from "./format";
import { StatusBadge } from "./status-badge";
import type { Status } from "./status-tones";

/** @public */
export type DocumentField = { label: string; value: ReactNode };

/** @public */
export type DocumentHistoryEntry = {
  id: string;
  /** What happened: "Uploaded", "Verified", "Rejected: the scan is unreadable". */
  label: string;
  at: string;
  /** Who did it; null for "Verified automatically" (DOC-12). */
  by: string | null;
};

export type DocumentDetailsProps = {
  /** The document type, or an organization document's name. */
  title: string;
  status?: Status;
  /** The type's custom field values (X-70), already formatted by the owner. */
  fields: DocumentField[];
  expiresOn?: string | null;
  description?: string | null;
  /** The `FileList` of the document's files. */
  files?: ReactNode;
  history?: DocumentHistoryEntry[];
  /** The actions the API allows here (verify, reject, withdraw). */
  actions?: ReactNode;
};

const noHistory: DocumentHistoryEntry[] = [];

// One document with its fields, status and history, for employee and organization documents
// alike (10-interface.md section 5, 02-rules/documents.md).
export function DocumentDetails({
  title,
  status,
  fields,
  expiresOn,
  description,
  files,
  history = noHistory,
  actions,
}: DocumentDetailsProps) {
  return (
    <div className="flex flex-col gap-6">
      <div className="flex flex-wrap items-center gap-2">
        <h2 className="text-base font-semibold">{title}</h2>
        {status === undefined ? null : <StatusBadge status={status} />}
      </div>
      {description === undefined || description === null || description === "" ? null : (
        <p className="text-sm whitespace-pre-wrap">{description}</p>
      )}
      <dl className="grid grid-cols-1 gap-x-6 gap-y-3 text-sm sm:grid-cols-[minmax(8rem,auto)_1fr]">
        {fields.map((field) => (
          <div key={field.label} className="contents">
            <dt className="text-muted-foreground">{field.label}</dt>
            <dd className="min-w-0 break-words">{field.value}</dd>
          </div>
        ))}
        {expiresOn === undefined ? null : (
          <div className="contents">
            <dt className="text-muted-foreground">Expires on</dt>
            <dd>{expiresOn === null ? "Does not expire" : <DateText value={expiresOn} />}</dd>
          </div>
        )}
      </dl>
      {files}
      {history.length === 0 ? null : (
        <section aria-label="History" className="flex flex-col gap-2">
          <h3 className="text-sm font-medium">History</h3>
          <ol className="flex flex-col gap-2 border-s ps-4 text-sm">
            {history.map((entry) => (
              <li key={entry.id} className="flex flex-col">
                <span>{entry.label}</span>
                <span className="text-xs text-muted-foreground">
                  <DateText value={entry.at} show="dateTime" />
                  {entry.by === null ? null : ` · ${entry.by}`}
                </span>
              </li>
            ))}
          </ol>
        </section>
      )}
      {actions === undefined ? null : (
        <div className="flex flex-wrap gap-2" data-print="hide">
          {actions}
        </div>
      )}
    </div>
  );
}
