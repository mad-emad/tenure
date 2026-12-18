import { UsersGroupRoundedIcon } from "@solar-icons/react/linear/users-group-rounded";

// How many people a company or department has: a quiet figure with the people mark, the same in
// the table and on a card.
export function PeopleCount({ count }: { count: number }) {
  return (
    <span className="inline-flex items-center gap-1.5 text-sm text-muted-foreground tabular-nums">
      <UsersGroupRoundedIcon aria-hidden className="size-4" />
      {count}
      <span className="sr-only">{count === 1 ? "person" : "people"}</span>
    </span>
  );
}
