"use client";

import type { ReactNode } from "react";
import { EmptyState } from "@/components/shared/empty-state";
import { UserCell } from "@/components/shared/user-cell";
import type { PersonCard } from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";
import type { LucideIcon } from "lucide-react";

export type PersonRow = { key: string; person: PersonCard; trailing: ReactNode };

// People on a card: picture, name, job title, and a date or label at the end edge.
export function PersonList({
  rows,
  empty,
  icon,
}: {
  rows: PersonRow[];
  empty: string;
  icon: LucideIcon;
}) {
  if (rows.length === 0) {
    return <EmptyState title={empty} icon={icon} />;
  }
  return (
    <ul className="flex flex-col divide-y">
      {rows.map((row) => (
        <li key={row.key} className="flex items-center justify-between gap-4 py-2">
          <UserCell
            person={{
              displayName: row.person.name,
              pictureUrl: row.person.pictureUrl,
              secondary: row.person.jobTitle === "" ? null : row.person.jobTitle,
            }}
            href={routes.person(row.person.id)}
          />
          <span className="shrink-0 text-end text-sm text-muted-foreground">{row.trailing}</span>
        </li>
      ))}
    </ul>
  );
}
