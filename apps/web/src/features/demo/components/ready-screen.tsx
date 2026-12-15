"use client";

import { CheckCircleIcon } from "@solar-icons/react/linear/check-circle";
import { ClockCircleIcon } from "@solar-icons/react/linear/clock-circle";
import { ShieldCheckIcon } from "@solar-icons/react/linear/shield-check";
import { UserRoundedIcon } from "@solar-icons/react/linear/user-rounded";
import { Login2Icon } from "@solar-icons/react/linear/login-2";
import { Avatar } from "@/components/shared/avatar";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import type { DemoCounts, DemoPersonCard, DemoPersonKey } from "@/lib/api/generated/model";
import { countsLine, deletionLine, firstName } from "../demo-text";
import { cn } from "@/lib/utils";
import { useNow } from "../hooks/use-now";
import { Arrive, Eyebrow } from "./stage-parts";

const accountLabels = { admin: "Admin", employee: "Employee" } as const;

// One person to enter as: who they are, what their account may do, what the demo shows through
// them, and the way in. The person the visitor is already viewing as is ringed.
function PersonCard({
  card,
  viewing,
  disabled,
  onEnter,
}: {
  card: DemoPersonCard;
  viewing: boolean;
  disabled: boolean;
  onEnter: (person: DemoPersonKey) => void;
}) {
  return (
    <li
      className={cn(
        "demo-stage-card flex flex-col gap-3 p-4 transition-shadow duration-150 ease-out",
        viewing && "ring-2 ring-ring",
      )}
    >
      <div className="flex items-center gap-3">
        <Avatar name={card.name} pictureUrl={null} size={40} decorative />
        <div className="min-w-0 flex-1">
          <h2 className="truncate text-base font-semibold">{card.name}</h2>
          <p className="truncate text-sm text-muted-foreground">{card.jobTitle}</p>
        </div>
        <Badge variant="outline">
          {card.accountKind === "admin" ? (
            <ShieldCheckIcon aria-hidden className="size-3.5" />
          ) : (
            <UserRoundedIcon aria-hidden className="size-3.5" />
          )}
          {accountLabels[card.accountKind]}
        </Badge>
      </div>
      <p className="text-sm text-pretty text-muted-foreground">{card.summary}</p>
      <Button
        variant={viewing ? "default" : "outline"}
        className="self-start"
        disabled={disabled}
        onClick={() => onEnter(card.person)}
      >
        <Login2Icon aria-hidden />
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
    <section className="flex flex-col gap-6" aria-labelledby="ready-title">
      <Arrive order={0}>
        <Eyebrow icon={CheckCircleIcon}>Ready</Eyebrow>
      </Arrive>
      <Arrive order={1} className="flex flex-col gap-3">
        <h1 id="ready-title">Your workspace is ready</h1>
        {counts === undefined ? null : (
          <p className="text-sm text-pretty text-muted-foreground">{countsLine(counts)}</p>
        )}
        <p className="flex items-center gap-2 text-sm text-muted-foreground">
          <ClockCircleIcon aria-hidden className="size-4 shrink-0" />
          {deletionLine(expiresAt, now)}
        </p>
        {viewing === undefined ? null : (
          <p className="text-sm">You are currently viewing as {viewing.name}.</p>
        )}
        {utc ? <p className="text-sm text-muted-foreground">Times are shown in UTC.</p> : null}
      </Arrive>
      <ul className="flex flex-col gap-3">
        {people.map((card, index) => (
          <Arrive key={card.person} order={index + 2}>
            <PersonCard
              card={card}
              viewing={card.person === current}
              disabled={pending}
              onEnter={onEnter}
            />
          </Arrive>
        ))}
      </ul>
    </section>
  );
}
