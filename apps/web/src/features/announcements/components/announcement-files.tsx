import { RecordAttachments } from "@/components/shared/record-attachments";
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
  const actions = useFiles(id, commentId);
  return (
    <RecordAttachments
      files={files}
      editable={editable}
      limit={commentId ? 3 : 5}
      samples={samples}
      {...actions}
    />
  );
}
