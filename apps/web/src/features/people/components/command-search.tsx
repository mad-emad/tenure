"use client";

import { useDeferredValue } from "react";
import { Avatar } from "@/components/shared/avatar";
import { useCommandSearch } from "@/components/shared/command-search";
import { CommandGroup, CommandItem } from "@/components/ui/command";
import { useListDirectory } from "@/lib/api/generated/people/people";
import { routes } from "@/lib/routes";

// The people part of the command search (05-architecture.md WEB-09, WEB-33): people of the
// directory whose name, job title or work email contains the query (PPL-60), so everyone signed in
// sees the same people the directory shows them.
export function PeopleCommandResults() {
  const { query, go } = useCommandSearch();
  const q = useDeferredValue(query.trim());
  const people = useListDirectory({ q, pageSize: 5 }, { query: { enabled: q.length >= 2 } });
  const items = q.length >= 2 ? (people.data?.items ?? []) : [];

  if (items.length === 0) {
    return null;
  }
  return (
    <CommandGroup heading="People">
      {items.map((person) => (
        <CommandItem
          key={person.id}
          value={`person ${person.name} ${person.jobTitle} ${person.workEmail} ${person.id}`}
          onSelect={() => go(routes.person(person.id))}
        >
          <Avatar name={person.name} pictureUrl={person.pictureUrl} size={24} decorative />
          <span className="truncate">{person.name}</span>
          {person.jobTitle !== "" && (
            <span className="truncate text-xs text-muted-foreground">{person.jobTitle}</span>
          )}
        </CommandItem>
      ))}
    </CommandGroup>
  );
}
