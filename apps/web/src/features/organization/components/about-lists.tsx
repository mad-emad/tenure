"use client";

import { Avatar } from "@/components/shared/avatar";
import { RowActions } from "@/components/shared/data-table/row-actions";
import { Card, CardContent } from "@/components/ui/card";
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
    <ol className="flex flex-col gap-3 border-s ps-4">
      {milestones.map((m) => (
        <li key={m.id} className="flex flex-col gap-2 sm:flex-row sm:items-start sm:gap-4">
          <span className="w-12 shrink-0 font-semibold tabular-nums">{m.year}</span>
          <div className="flex min-w-0 flex-1 flex-col gap-1">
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
          <Card>
            <CardContent className="flex items-center gap-3">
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
            </CardContent>
          </Card>
        </li>
      ))}
    </ul>
  );
}
