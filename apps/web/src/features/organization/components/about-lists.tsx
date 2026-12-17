"use client";

import { Avatar } from "@/components/shared/avatar";
import { RowActions } from "@/components/shared/data-table/row-actions";
import { Card } from "@/components/ui/card";
import type { BoardMemberResponse, MilestoneResponse } from "@/lib/api/generated/model";
import { boardRoleLabel } from "../schemas";
import type { Editing } from "./about-dialogs";

// The milestones by year then title (ORG-42), with the Admin's actions.
export function Milestones({
  milestones,
  canEdit,
  onEdit,
}: {
  milestones: MilestoneResponse[];
  canEdit: boolean;
  onEdit: (editing: Editing) => void;
}) {
  return (
    <ol className="flex flex-col gap-4 border-s ps-4">
      {milestones.map((m) => (
        // On a phone the year and the Admin's actions share the first line, one at each end, and
        // the words run under them; from sm up the three stand side by side. The 40 px button
        // gives up 8 px above and below, so it sits on the year's line without making it taller.
        <li
          key={m.id}
          className="grid grid-cols-[1fr_auto] items-center gap-x-4 gap-y-1 sm:grid-cols-[3rem_1fr_auto] sm:items-start"
        >
          <span className="font-semibold tabular-nums">{m.year}</span>
          <div className="col-span-2 row-start-2 flex min-w-0 flex-col gap-1 sm:col-span-1 sm:col-start-2 sm:row-start-1">
            <h3 className="font-medium break-words">{m.title}</h3>
            {m.description === "" ? null : (
              <p className="text-sm whitespace-pre-line text-muted-foreground">{m.description}</p>
            )}
            {m.imageUrl === null ? null : (
              <img
                src={m.imageUrl}
                alt=""
                width={384}
                height={192}
                className="mt-1 h-auto max-h-48 w-fit max-w-full rounded-md border object-contain"
              />
            )}
          </div>
          {canEdit ? (
            <div className="col-start-2 row-start-1 -my-2 sm:col-start-3">
              <RowActions
                name={m.title}
                actions={[
                  { label: "Edit", onSelect: () => onEdit({ kind: "milestone", milestone: m }) },
                  {
                    label: "Change image",
                    onSelect: () => onEdit({ kind: "milestone-image", milestone: m }),
                  },
                  {
                    label: "Delete",
                    destructive: true,
                    onSelect: () => onEdit({ kind: "delete-milestone", milestone: m }),
                  },
                ]}
              />
            </div>
          ) : null}
        </li>
      ))}
    </ol>
  );
}

// The board by role order then name (ORG-43), with the Admin's actions.
export function Board({
  members,
  canEdit,
  onEdit,
}: {
  members: BoardMemberResponse[];
  canEdit: boolean;
  onEdit: (editing: Editing) => void;
}) {
  return (
    <ul className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
      {members.map((b) => (
        <li key={b.id}>
          <Card className="flex-row items-center gap-3">
            <Avatar name={b.name} pictureUrl={b.pictureUrl} size={64} />
            <div className="flex min-w-0 flex-1 flex-col">
              <span className="truncate font-medium">{b.name}</span>
              <span className="text-sm text-muted-foreground">{boardRoleLabel(b.role)}</span>
            </div>
            {canEdit ? (
              <RowActions
                name={b.name}
                actions={[
                  { label: "Edit", onSelect: () => onEdit({ kind: "member", member: b }) },
                  {
                    label: "Change picture",
                    onSelect: () => onEdit({ kind: "member-picture", member: b }),
                  },
                  {
                    label: "Remove",
                    destructive: true,
                    onSelect: () => onEdit({ kind: "delete-member", member: b }),
                  },
                ]}
              />
            ) : null}
          </Card>
        </li>
      ))}
    </ul>
  );
}
