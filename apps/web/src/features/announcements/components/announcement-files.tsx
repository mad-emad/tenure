import { useState } from "react";
import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { FileUpload } from "@/components/shared/file-upload";
import { SamplePicker } from "@/components/shared/sample-picker";
import { Button } from "@/components/ui/button";
import { notify } from "@/components/shared/notify";
import { problemMessage } from "@/lib/api/problem";
import { useSession } from "@/lib/session/session-provider";
import type { AttachmentResponse } from "@/lib/api/generated/model";
import {
  useAddAnnouncementAttachment,
  useDeleteAnnouncementAttachment,
  useAddAnnouncementCommentAttachment,
  useDeleteAnnouncementCommentAttachment,
} from "@/lib/api/generated/announcements/announcements";
import { useInvalidateAnnouncements } from "../hooks/use-invalidate-announcements";

const samples = [
  { key: "sample/handbook.pdf", label: "Handbook" },
  { key: "sample/policy.pdf", label: "Policy" },
];
function useFiles(id: string, commentId?: string) {
  const refresh = useInvalidateAnnouncements(id);
  const add = useAddAnnouncementAttachment(),
    remove = useDeleteAnnouncementAttachment();
  const addComment = useAddAnnouncementCommentAttachment(),
    removeComment = useDeleteAnnouncementCommentAttachment();
  async function upload(data: { file: File } | { sampleKey: string }) {
    if (commentId) await addComment.mutateAsync({ id, commentId, data });
    else await add.mutateAsync({ id, data });
    await refresh(commentId);
  }
  async function detach(attachmentId: string) {
    if (commentId) await removeComment.mutateAsync({ id, commentId, attachmentId });
    else await remove.mutateAsync({ id, attachmentId });
    await refresh(commentId);
  }
  return { upload, detach, pending: add.isPending || addComment.isPending };
}
export function AnnouncementFiles({
  id,
  commentId,
  files,
  editable,
}: {
  id: string;
  commentId?: string;
  files: AttachmentResponse[];
  editable: boolean;
}) {
  const { organization } = useSession();
  const [selected, setSelected] = useState<AttachmentResponse | null>(null);
  const { upload, detach, pending } = useFiles(id, commentId);
  const remaining = (commentId ? 3 : 5) - files.length;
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
          {editable ? (
            <Button
              size="sm"
              variant="ghost"
              aria-label={"Remove " + file.fileName}
              onClick={() => setSelected(file)}
            >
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
