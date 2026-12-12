"use client";

import { Avatar } from "@/components/shared/avatar";
import { Button } from "@/components/ui/button";
import type { DemoCounts, DemoPersonCard, DemoPersonKey } from "@/lib/api/generated/model";
import { countsLine, deletionLine, firstName } from "../demo-text";
import { useNow } from "../hooks/use-now";

const accountLabels = { admin: "Admin", employee: "Employee" } as const;

function PersonCard({
  card,
  disabled,
  onEnter,
}: {
  card: DemoPersonCard;
  disabled: boolean;
  onEnter: (person: DemoPersonKey) => void;
}) {
  return (
    <li className="flex flex-col gap-4 rounded-lg border bg-card p-5 shadow-card">
      <div className="flex items-center gap-3">
        <Avatar name={card.name} pictureUrl={null} size={40} decorative />
        <div className="min-w-0">
          <h2 className="font-semibold">{card.name}</h2>
          <p className="text-sm text-muted-foreground">{card.jobTitle}</p>
        </div>
      </div>
      <p className="text-xs font-medium text-muted-foreground">{accountLabels[card.accountKind]}</p>
      <p className="flex-1 text-sm">{card.summary}</p>
      <Button disabled={disabled} onClick={() => onEnter(card.person)}>
        Enter as {firstName(card.name)}
      </Button>
    </li>
  );
}

// The "ready" screen (09-demo.md §2.4): the counts, the deletion time in the visitor's own time,
// and the three people, all from the server's data (DEMO-15). With a live session it also says
// who the visitor is viewing as (DEMO-16).
export function ReadyScreen({
  people,
  expiresAt,
  counts,
  current,
  utc,
  pending,
  onEnter,
}: {
  people: DemoPersonCard[];
  expiresAt: string;
  counts: DemoCounts | undefined;
  current: DemoPersonKey | undefined;
  utc: boolean;
  pending: boolean;
  onEnter: (person: DemoPersonKey) => void;
}) {
  const now = useNow(60_000);
  const viewing = people.find((card) => card.person === current);
  return (
    <section className="flex w-full max-w-5xl flex-col gap-6" aria-labelledby="ready-title">
      <div className="flex flex-col items-center gap-2 text-center">
        <h1 id="ready-title" className="text-2xl font-semibold">
          Your workspace is ready
        </h1>
        {counts === undefined ? null : (
          <p className="text-sm text-muted-foreground">{countsLine(counts)}</p>
        )}
        <p className="text-sm text-muted-foreground">{deletionLine(expiresAt, now)}</p>
        {viewing === undefined ? null : (
          <p className="text-sm">You are currently viewing as {viewing.name}.</p>
        )}
        {utc ? <p className="text-sm text-muted-foreground">Times are shown in UTC.</p> : null}
      </div>
      <ul className="grid gap-4 md:grid-cols-3">
        {people.map((card) => (
          <PersonCard key={card.person} card={card} disabled={pending} onEnter={onEnter} />
        ))}
      </ul>
    </section>
  );
}
