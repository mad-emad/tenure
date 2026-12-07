"use client";

import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { notify } from "@/components/shared/notify";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import type {
  AboutResponse,
  BoardMemberResponse,
  MilestoneResponse,
} from "@/lib/api/generated/model";
import {
  useDeleteBoardMember,
  useDeleteMilestone,
  useRemoveAboutHeroImage,
  useRemoveBoardMemberPicture,
  useRemoveMilestoneImage,
  useReplaceAboutHeroImage,
  useReplaceBoardMemberPicture,
  useReplaceMilestoneImage,
} from "@/lib/api/generated/organization/organization";
import { problemMessage } from "@/lib/api/problem";
import { useInvalidateAbout } from "../hooks/use-invalidate-about";
import { ImageControl } from "./image-control";

/** What the Admin is changing on the About page. */
export type Editing =
  | { kind: "texts" }
  | { kind: "hero" }
  | { kind: "milestone"; milestone: MilestoneResponse | null }
  | { kind: "milestone-image"; milestone: MilestoneResponse }
  | { kind: "delete-milestone"; milestone: MilestoneResponse }
  | { kind: "member"; member: BoardMemberResponse | null }
  | { kind: "member-picture"; member: BoardMemberResponse }
  | { kind: "delete-member"; member: BoardMemberResponse };

// One image of the page in a dialog: the hero image, a milestone's image or a member's picture.
function ImageDialog({
  title,
  label,
  url,
  onUpload,
  onRemove,
  onClose,
}: {
  title: string;
  label: string;
  url: string | null;
  onUpload: (file: File) => Promise<unknown>;
  onRemove: () => Promise<unknown>;
  onClose: () => void;
}) {
  return (
    <Dialog open onOpenChange={(open) => (open ? undefined : onClose())}>
      <DialogContent>
        <DialogHeader>
          <DialogTitle>{title}</DialogTitle>
          <DialogDescription>A PNG, JPEG or WebP image.</DialogDescription>
        </DialogHeader>
        <ImageControl label={label} url={url} onUpload={onUpload} onRemove={onRemove} />
      </DialogContent>
    </Dialog>
  );
}

export function ImageDialogs({
  about,
  editing,
  onClose,
}: {
  about: AboutResponse;
  editing: Editing;
  onClose: () => void;
}) {
  const invalidate = useInvalidateAbout();
  const options = { mutation: { onSuccess: invalidate } };
  const replaceHero = useReplaceAboutHeroImage(options);
  const removeHero = useRemoveAboutHeroImage(options);
  const replaceImage = useReplaceMilestoneImage(options);
  const removeImage = useRemoveMilestoneImage(options);
  const replacePicture = useReplaceBoardMemberPicture(options);
  const removePicture = useRemoveBoardMemberPicture(options);

  if (editing.kind === "hero") {
    return (
      <ImageDialog
        title="Hero image"
        label="Hero image"
        url={about.heroImageUrl}
        onUpload={(file) => replaceHero.mutateAsync({ data: { file } })}
        onRemove={() => removeHero.mutateAsync()}
        onClose={onClose}
      />
    );
  }
  if (editing.kind === "milestone-image") {
    // The dialog shows the image the page now holds, so it follows an upload.
    const current = about.milestones.find((m) => m.id === editing.milestone.id);
    return (
      <ImageDialog
        title={`Image for ${editing.milestone.title}`}
        label="Image"
        url={current?.imageUrl ?? null}
        onUpload={(file) => replaceImage.mutateAsync({ id: editing.milestone.id, data: { file } })}
        onRemove={() => removeImage.mutateAsync({ id: editing.milestone.id })}
        onClose={onClose}
      />
    );
  }
  if (editing.kind === "member-picture") {
    const current = about.boardMembers.find((b) => b.id === editing.member.id);
    return (
      <ImageDialog
        title={`Picture of ${editing.member.name}`}
        label="Picture"
        url={current?.pictureUrl ?? null}
        onUpload={(file) => replacePicture.mutateAsync({ id: editing.member.id, data: { file } })}
        onRemove={() => removePicture.mutateAsync({ id: editing.member.id })}
        onClose={onClose}
      />
    );
  }
  return null;
}

export function DeleteDialogs({ editing, onClose }: { editing: Editing; onClose: () => void }) {
  const invalidate = useInvalidateAbout();
  const deleteMilestone = useDeleteMilestone({ mutation: { onSuccess: invalidate } });
  const deleteMember = useDeleteBoardMember({ mutation: { onSuccess: invalidate } });

  if (editing.kind === "delete-milestone") {
    return (
      <ConfirmDialog
        open
        onOpenChange={(open) => (open ? undefined : onClose())}
        title={`Delete milestone ${editing.milestone.title}?`}
        description="The milestone and its image are deleted. This cannot be undone."
        confirmLabel="Delete milestone"
        destructive
        pending={deleteMilestone.isPending}
        error={deleteMilestone.error === null ? undefined : problemMessage(deleteMilestone.error)}
        onConfirm={async () => {
          await deleteMilestone.mutateAsync({ id: editing.milestone.id });
          notify.success("Milestone deleted.");
        }}
      />
    );
  }
  if (editing.kind === "delete-member") {
    return (
      <ConfirmDialog
        open
        onOpenChange={(open) => (open ? undefined : onClose())}
        title={`Remove ${editing.member.name} from the board?`}
        description="The board member and their picture are deleted. This cannot be undone."
        confirmLabel="Remove board member"
        destructive
        pending={deleteMember.isPending}
        error={deleteMember.error === null ? undefined : problemMessage(deleteMember.error)}
        onConfirm={async () => {
          await deleteMember.mutateAsync({ id: editing.member.id });
          notify.success("Board member removed.");
        }}
      />
    );
  }
  return null;
}
