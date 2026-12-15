"use client";

import { CheckCircleIcon } from "@solar-icons/react/linear/check-circle";
import { Login2Icon } from "@solar-icons/react/linear/login-2";
import { useId, useState } from "react";
import { notify } from "@/components/shared/notify";
import { Avatar, AvatarFallback, AvatarImage } from "@/components/ui/avatar";
import { Button } from "@/components/ui/button";
import type { DemoPersonCard, DemoPersonKey } from "@/lib/api/generated/model";
import { deletionLine, firstName } from "../demo-text";
import { useNow } from "../hooks/use-now";
import { StageText } from "./stage-parts";

// One of the three as a radio: the picture, the name and what the person is at the company.
function PersonRadio({
  person,
  checked,
  disabled,
  onChoose,
}: {
  person: DemoPersonCard;
  checked: boolean;
  disabled: boolean;
  onChoose: () => void;
}) {
  const id = useId();
  return (
    <label htmlFor={id} className="stage-choice flex items-center gap-3 p-3">
      <input
        id={id}
        type="radio"
        name="person"
        className="sr-only"
        checked={checked}
        disabled={disabled}
        onChange={onChoose}
      />
      <Avatar className="size-10">
        <AvatarImage src={person.pictureUrl ?? undefined} alt="" />
        <AvatarFallback>{firstName(person.name).charAt(0)}</AvatarFallback>
      </Avatar>
      <span className="flex min-w-0 flex-1 flex-col">
        <span className="truncate text-sm font-medium">{person.name}</span>{" "}
        <span className="truncate text-sm font-normal text-muted-foreground">
          {person.jobTitle}
        </span>
      </span>
      {checked ? <CheckCircleIcon aria-hidden className="size-5 shrink-0" /> : null}
    </label>
  );
}

// The "ready" screen (09-demo.md §2.4): the three people as one choice, all from the server's
// data (DEMO-15), and one button that enters. With a live session it opens on the person the
// visitor is already viewing as (DEMO-16).
export function ReadyScreen({
  people,
  expiresAt,
  current,
  utc,
  onEnter,
}: {
  people: DemoPersonCard[];
  expiresAt: string;
  current: DemoPersonKey | undefined;
  utc: boolean;
  onEnter: (person: DemoPersonKey) => Promise<void>;
}) {
  const now = useNow(60_000);
  const [chosen, setChosen] = useState<DemoPersonKey>(current ?? "hrAdmin");
  // Stays on until the app's page replaces this one.
  const [pending, setPending] = useState(false);
  const card = people.find((person) => person.person === chosen);
  if (card === undefined) {
    return null;
  }
  return (
    <form
      aria-labelledby="ready-title"
      onSubmit={(event) => {
        event.preventDefault();
        setPending(true);
        onEnter(card.person).catch((error: unknown) => {
          setPending(false);
          notify.problem(error);
        });
      }}
    >
      <StageText
        titleId="ready-title"
        title="Your workspace is ready to use"
        lead="Choose who to enter as."
        action={
          <Button type="submit" pending={pending}>
            {pending ? null : <Login2Icon aria-hidden className="rtl:rotate-180" />}
            Enter as {firstName(card.name)}
          </Button>
        }
        note={[deletionLine(expiresAt, now), utc ? "Times are shown in UTC." : ""].join(" ").trim()}
      >
        <div role="radiogroup" aria-label="Who to enter as" className="flex flex-col gap-2">
          {people.map((person) => (
            <PersonRadio
              key={person.person}
              person={person}
              checked={person.person === chosen}
              disabled={pending}
              onChoose={() => setChosen(person.person)}
            />
          ))}
        </div>
      </StageText>
    </form>
  );
}
