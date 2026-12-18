import type { Route } from "next";
import Link from "next/link";
import { cn } from "@/lib/utils";
import { linkClasses } from "@/components/ui/focus";
import { Avatar } from "./avatar";

export type UserCellPerson = {
  displayName: string;
  pictureUrl: string | null;
  secondary?: string | null;
};

// A person in a table, card, picker or list: avatar, name, optional second line; a link to the
// profile when the viewer may open it (10-interface.md section 5).
export function UserCell({
  person,
  href,
  size = "default",
  className,
}: {
  person: UserCellPerson;
  href?: Route;
  size?: "sm" | "default";
  className?: string;
}) {
  const secondary = person.secondary ?? null;
  const name =
    href === undefined ? (
      <span className="truncate font-medium">{person.displayName}</span>
    ) : (
      <Link href={href} className={cn(linkClasses, "truncate")}>
        {person.displayName}
      </Link>
    );
  const picture = (
    <Avatar
      name={person.displayName}
      pictureUrl={person.pictureUrl}
      size={size === "sm" ? 24 : 32}
      decorative
    />
  );
  return (
    <span className={cn("flex min-w-0 items-center gap-2 text-sm", className)}>
      {/* The picture opens the profile too. The name beside it is the link a keyboard and a
          screen reader meet, so the picture stays out of their way. */}
      {href === undefined ? (
        picture
      ) : (
        <Link href={href} tabIndex={-1} aria-hidden className="flex shrink-0 rounded-full">
          {picture}
        </Link>
      )}
      <span className="flex min-w-0 flex-col">
        {name}
        {secondary === null || size === "sm" ? null : (
          <span className="truncate text-xs text-muted-foreground">{secondary}</span>
        )}
      </span>
    </span>
  );
}
