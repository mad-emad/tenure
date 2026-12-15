"use client";
import { TrashBinTrashIcon } from "@solar-icons/react/linear/trash-bin-trash";
import { useState } from "react";
import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { FileUpload } from "@/components/shared/file-upload";
import { SamplePicker } from "@/components/shared/sample-picker";
import { Button } from "@/components/ui/button";
import { notify } from "@/components/shared/notify";
import { problemMessage } from "@/lib/api/problem";
import { useSession } from "@/lib/session/session-provider";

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
    <div className="grid gap-2">
      {files.map((file) => (
        <div key={file.id} className="flex items-center gap-2">
          <a
            className="min-w-0 text-sm wrap-anywhere underline"
            href={file.url}
            download={file.fileName}
          >
            {file.fileName}
          </a>
          {editable && files.length > minimum ? (
            <Button
              variant="ghost"
              aria-label={"Remove " + file.fileName}
              onClick={() => setSelected(file)}
            >
              <TrashBinTrashIcon aria-hidden />
              Remove
            </Button>
          ) : null}
        </div>
      ))}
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
