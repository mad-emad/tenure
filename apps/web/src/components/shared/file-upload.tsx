"use client";

import { CloseIcon } from "@solar-icons/react/linear/close";
import { FileIcon } from "@solar-icons/react/linear/file";
import { GalleryIcon } from "@solar-icons/react/linear/gallery";
import { UploadMinimalisticIcon } from "@solar-icons/react/linear/upload-minimalistic";
import { type ChangeEvent, useId, useRef, useState } from "react";
import { Button } from "@/components/ui/button";
import { IconButton } from "@/components/ui/icon-button";
import { problemMessage } from "@/lib/api/problem";
import {
  acceptHint,
  acceptedTypes,
  type FileKind,
  fileProblem,
  formatFileSize,
} from "./file-rules";

export type FileUploadProps = {
  kind: FileKind;
  /** The button's text: "Upload receipt". */
  label: string;
  /** Uploads one file; the owning feature binds its generated upload call (X-60). */
  onUpload: (file: File) => Promise<unknown>;
  /** How many more files the owner may have; the button disables at 0. */
  remaining?: number;
  disabled?: boolean;
};

// Every upload (10-interface.md section 5): presentational, it checks type and size (X-61), shows
// progress while the owner's upload runs, and reports a refusal under the button. In a demo
// organization the owning feature renders the sample picker instead (09-demo.md).
export function FileUpload({
  kind,
  label,
  onUpload,
  remaining,
  disabled = false,
}: FileUploadProps) {
  const inputRef = useRef<HTMLInputElement>(null);
  const hintId = useId();
  const [uploading, setUploading] = useState<string | null>(null);
  const [problems, setProblems] = useState<string[]>([]);
  const full = remaining !== undefined && remaining <= 0;

  async function upload(event: ChangeEvent<HTMLInputElement>) {
    const files = [...(event.target.files ?? [])].slice(0, remaining ?? Number.POSITIVE_INFINITY);
    event.target.value = "";
    const found = files.map((file) => fileProblem(file, kind)).filter((p) => p !== null);
    const valid = files.filter((file) => fileProblem(file, kind) === null);
    if (valid.length > 0) {
      setUploading(valid.length === 1 ? (valid[0]?.name ?? "") : `${String(valid.length)} files`);
    }
    const results = await Promise.allSettled(valid.map((file) => onUpload(file)));
    results.forEach((result, index) => {
      if (result.status === "rejected") {
        found.push(`${valid[index]?.name ?? "A file"}: ${problemMessage(result.reason)}`);
      }
    });
    setUploading(null);
    setProblems(found);
  }

  return (
    <div className="flex flex-col gap-2">
      <input
        ref={inputRef}
        type="file"
        className="sr-only"
        tabIndex={-1}
        aria-hidden
        accept={acceptedTypes(kind).join(",")}
        multiple={remaining === undefined || remaining > 1}
        onChange={(event) => void upload(event)}
      />
      <Button
        variant="outline"
        className="self-start"
        aria-describedby={hintId}
        pending={uploading !== null}
        disabled={disabled || full}
        onClick={() => inputRef.current?.click()}
      >
        <UploadMinimalisticIcon aria-hidden />
        {label}
      </Button>
      <p id={hintId} className="text-xs text-muted-foreground">
        {full ? "The most files allowed are attached." : acceptHint(kind)}
      </p>
      {uploading === null ? null : (
        <output className="flex items-center gap-2 text-sm">
          <span className="h-1 w-24 overflow-hidden rounded-full bg-muted">
            <span className="block h-full w-1/2 rounded-full bg-primary motion-safe:animate-pulse" />
          </span>
          Uploading {uploading}…
        </output>
      )}
      {problems.map((problem) => (
        <p key={problem} role="alert" className="text-xs font-medium text-danger-foreground">
          {problem}
        </p>
      ))}
    </div>
  );
}

export type FileListItem = {
  id: string;
  name: string;
  contentType: string;
  size: number;
  /** The download, through the API (X-62). */
  href?: string;
};

// Attached files with their type and size; the remove button is always visible, never only on
// hover (10-interface.md section 5).
export function FileList({
  files,
  onRemove,
  disabled = false,
}: {
  files: FileListItem[];
  onRemove?: (file: FileListItem) => void;
  disabled?: boolean;
}) {
  if (files.length === 0) {
    return null;
  }
  return (
    <ul className="flex flex-col divide-y rounded-md border">
      {files.map((file) => {
        const Icon = file.contentType.startsWith("image/") ? GalleryIcon : FileIcon;
        return (
          <li key={file.id} className="flex items-center gap-3 px-3 py-2 text-sm">
            <Icon aria-hidden className="size-4 shrink-0 text-muted-foreground" />
            {file.href === undefined ? (
              <span className="min-w-0 flex-1 truncate">{file.name}</span>
            ) : (
              <a
                href={file.href}
                className="min-w-0 flex-1 truncate font-medium hover:underline"
                download
              >
                {file.name}
              </a>
            )}
            <span className="shrink-0 text-xs text-muted-foreground tabular-nums">
              {formatFileSize(file.size)}
            </span>
            {onRemove === undefined ? null : (
              <IconButton
                label={`Remove ${file.name}`}
                variant="ghost"
                disabled={disabled}
                onClick={() => onRemove(file)}
              >
                <CloseIcon aria-hidden />
              </IconButton>
            )}
          </li>
        );
      })}
    </ul>
  );
}
