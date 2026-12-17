"use client";

import { MenuDotsIcon } from "@solar-icons/react/linear/menu-dots";
import { PenIcon } from "@solar-icons/react/linear/pen";
import { TrashBinTrashIcon } from "@solar-icons/react/linear/trash-bin-trash";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import { IconButton } from "@/components/ui/icon-button";

// A 32 px button on the name's 20 px line: the negative margin keeps the line its own height.
const onNameLine = "-my-1.5 size-8 shrink-0";

// What the viewer may do to a comment, at the far end of the name's line. One allowed action
// stands there as its own button; a menu opens only when there is a choice to make.
export function CommentActions({
  can,
  onEdit,
  onDelete,
}: {
  can: { edit: boolean; delete: boolean };
  onEdit: () => void;
  onDelete: () => void;
}) {
  if (!can.edit && !can.delete) {
    return null;
  }
  if (!can.delete) {
    return (
      <IconButton label="Edit comment" className={onNameLine} onClick={onEdit}>
        <PenIcon aria-hidden />
      </IconButton>
    );
  }
  if (!can.edit) {
    return (
      <IconButton label="Delete comment" className={onNameLine} onClick={onDelete}>
        <TrashBinTrashIcon aria-hidden />
      </IconButton>
    );
  }
  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>
        <IconButton label="Comment actions" tooltip={false} className={onNameLine}>
          <MenuDotsIcon aria-hidden />
        </IconButton>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="end">
        <DropdownMenuItem onSelect={onEdit}>
          <PenIcon aria-hidden />
          Edit
        </DropdownMenuItem>
        <DropdownMenuItem destructive onSelect={onDelete}>
          <TrashBinTrashIcon aria-hidden />
          Delete
        </DropdownMenuItem>
      </DropdownMenuContent>
    </DropdownMenu>
  );
}
