"use client";
import { FileIcon } from "@solar-icons/react/linear/file";
import { TrashBinTrashIcon } from "@solar-icons/react/linear/trash-bin-trash";
import { useState } from "react";
import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { FileUpload } from "@/components/shared/file-upload";
import { SamplePicker } from "@/components/shared/sample-picker";
import { linkClasses } from "@/components/ui/focus";
import { IconButton } from "@/components/ui/icon-button";
import { notify } from "@/components/shared/notify";
import { problemMessage } from "@/lib/api/problem";
import { useSession } from "@/lib/session/session-provider";
import { cn } from "@/lib/utils";

type Attachment = { id: string; fileName: string; url: string };
type Props = {
  files: Attachment[];
  editable: boolean;
  limit: number;
  minimum?: number;
  pending: boolean;
  samples: { key: string; label: string }[];
  upload: (source: { file: File } | { sampleKey: string }) => Promise<void>;
  detach: (id: string) => Promise<void>;
};
// A file is a chip: its name downloads it, and the bin, when it may go, sits inside.
function FileChip({ file, onRemove }: { file: Attachment; onRemove: (() => void) | undefined }) {
  return (
    <li className="flex max-w-full min-w-0 items-center gap-2 rounded-lg bg-background ps-3 text-sm">
      <FileIcon aria-hidden className="size-4 shrink-0 text-muted-foreground" />
      <a
        className={cn(linkClasses, "min-w-0 truncate py-2 font-normal")}
        href={file.url}
        download={file.fileName}
      >
        {file.fileName}
      </a>
      {onRemove === undefined ? (
        <span aria-hidden className="w-1" />
      ) : (
        <IconButton variant="ghost" label={"Remove " + file.fileName} onClick={onRemove}>
          <TrashBinTrashIcon aria-hidden />
        </IconButton>
      )}
    </li>
  );
}

export function RecordAttachments({
  files,
  editable,
  limit,
  minimum = 0,
  pending,
  upload,
  detach,
  samples,
}: Props) {
  const { organization } = useSession();
  const [selected, setSelected] = useState<Attachment | null>(null);
  const remaining = limit - files.length;
  if (!editable && !files.length) return null;
  return (
    <div className="flex flex-col gap-2">
      {files.length === 0 ? null : (
        <ul className="flex flex-wrap gap-2">
          {files.map((file) => (
            <FileChip
              key={file.id}
              file={file}
              onRemove={editable && files.length > minimum ? () => setSelected(file) : undefined}
            />
          ))}
        </ul>
      )}
      {editable && remaining > 0 ? (
        organization.isDemo ? (
          <SamplePicker
            samples={samples}
            pending={pending}
            onPick={(sampleKey) =>
              void upload({ sampleKey }).catch((error) => notify.error(problemMessage(error)))
            }
          />
        ) : (
          <FileUpload
            kind="document"
            label="Attach files"
            remaining={remaining}
            disabled={pending}
            onUpload={(file) => upload({ file })}
          />
        )
      ) : null}
      {selected ? (
        <ConfirmDialog
          open
          onOpenChange={(open) => {
            if (!open) setSelected(null);
          }}
          title={"Remove " + selected.fileName + "?"}
          description="This permanently removes the attachment."
          confirmLabel="Remove file"
          destructive
          onConfirm={() => detach(selected.id)}
        />
      ) : null}
    </div>
  );
}
