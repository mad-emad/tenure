"use client";

import { type KeyboardEvent, useId, useRef, useState } from "react";
import { Command, CommandItem, CommandList } from "@/components/ui/command";
import { glassSurface } from "@/components/ui/surface";
import { Textarea } from "@/components/ui/textarea";
import { cn } from "@/lib/utils";
import type { FieldControlProps } from "./field-frame";
import {
  activeQuery,
  insertMention,
  type MentionPerson,
  segments,
  toDisplay,
  toStored,
} from "./mention-text";
import type { PersonOption } from "./person-picker";
import { UserCell } from "./user-cell";

export type MentionInputProps = Partial<FieldControlProps> & {
  /** The stored text, mentions as `@[employeeId]` (X-83). */
  value: string;
  onChange: (stored: string) => void;
  onBlur?: () => void;
  /** The names of the people already mentioned in `value`. */
  names: Record<string, string>;
  /** The current suggestions; the feature binds them to the employee search (`q`). */
  people: PersonOption[];
  /** Called with each typed `@query`; the input calls no API itself. */
  onSearch: (query: string) => void;
  maxLength?: number;
  rows?: number;
  /**
   * The comment box: one line tall, growing as the text wraps, with no resize corner, rounded
   * like a speech bubble, and room at its end for the send button that sits inside it.
   */
  compact?: boolean;
  placeholder?: string;
  disabled?: boolean;
};

type Suggesting = { start: number; caret: number };

// Keeps the edited text and the chosen mentions, and adopts a new `value` from outside (a reset
// after posting) during render.
function useMentionText(
  value: string,
  names: Record<string, string>,
  onChange: (stored: string) => void,
) {
  const [state, setState] = useState(() => ({ source: value, ...toDisplay(value, names) }));
  if (state.source !== value) {
    setState({ source: value, ...toDisplay(value, names) });
  }
  function update(text: string, mentions: MentionPerson[]) {
    const kept = mentions.filter((person) => text.includes(`@${person.displayName}`));
    const stored = toStored(text, kept);
    setState({ source: stored, text, mentions: kept });
    onChange(stored);
  }
  return { text: state.text, mentions: state.mentions, update };
}

function Suggestions({
  id,
  people,
  onPick,
}: {
  id: string;
  people: PersonOption[];
  onPick: (person: PersonOption) => void;
}) {
  return (
    <CommandList
      id={id}
      aria-label="People to mention"
      className={cn(glassSurface, "absolute inset-x-0 top-full z-50 mt-1")}
    >
      {people.map((person) => (
        <CommandItem
          key={person.id}
          value={person.id}
          onMouseDown={(event) => event.preventDefault()}
          onSelect={() => onPick(person)}
        >
          <UserCell person={person} size="sm" />
        </CommandItem>
      ))}
    </CommandList>
  );
}

// Which suggestion the list has selected, for the text box's `aria-activedescendant`.
function selectedOptionId(listId: string): string | undefined {
  return document.getElementById(listId)?.querySelector('[aria-selected="true"]')?.id;
}

// The one text box with mentions, for announcements and every comment box (10-interface.md
// section 5): typing `@` and a name opens a list of people; the arrows move through it, Enter or
// a click picks one, Escape closes it. The list is the command primitive's listbox.
export function MentionInput({
  value,
  onChange,
  onBlur,
  names,
  people,
  onSearch,
  maxLength,
  rows = 3,
  compact = false,
  placeholder,
  disabled,
  ...control
}: MentionInputProps) {
  const listId = useId();
  const textareaRef = useRef<HTMLTextAreaElement>(null);
  const { text, mentions, update } = useMentionText(value, names, onChange);
  const [suggesting, setSuggesting] = useState<Suggesting | null>(null);
  const [activeId, setActiveId] = useState<string | undefined>(undefined);
  const open = suggesting !== null && people.length > 0;

  function track(nextText: string, caret: number) {
    const query = activeQuery(nextText, caret);
    setSuggesting(query === null ? null : { start: query.start, caret });
    if (query !== null) {
      onSearch(query.query);
    }
  }

  function choose(person: PersonOption) {
    if (suggesting === null) {
      return;
    }
    const next = insertMention(text, suggesting.start, suggesting.caret, person.displayName);
    update(next.text, [...mentions, { id: person.id, displayName: person.displayName }]);
    setSuggesting(null);
    requestAnimationFrame(() => textareaRef.current?.setSelectionRange(next.caret, next.caret));
  }

  // Closed, the keys stay with the text box (Enter is a new line); open, the list takes the
  // arrows and Enter, and Escape closes it.
  function onKeyDown(event: KeyboardEvent<HTMLTextAreaElement>) {
    if (!open) {
      event.stopPropagation();
    } else if (event.key === "Escape") {
      event.preventDefault();
      event.stopPropagation();
      setSuggesting(null);
    }
  }

  return (
    <Command
      shouldFilter={false}
      loop
      className="relative overflow-visible"
      onValueChange={() => requestAnimationFrame(() => setActiveId(selectedOptionId(listId)))}
    >
      <Textarea
        {...control}
        ref={textareaRef}
        aria-autocomplete="list"
        aria-controls={open ? listId : undefined}
        aria-activedescendant={open ? activeId : undefined}
        rows={rows}
        className={
          compact ? "max-h-40 min-h-10 resize-none rounded-xl py-2.25 ps-4 pe-11" : undefined
        }
        maxLength={maxLength}
        placeholder={placeholder}
        disabled={disabled}
        value={text}
        onKeyDown={onKeyDown}
        onBlur={() => {
          setSuggesting(null);
          onBlur?.();
        }}
        onChange={(event) => {
          update(event.target.value, mentions);
          track(event.target.value, event.target.selectionStart);
        }}
      />
      {open ? <Suggestions id={listId} people={people} onPick={choose} /> : null}
    </Command>
  );
}

// Stored text shown to a reader: plain text, line breaks kept, mentions as names (X-81, X-83).
export function MentionText({ text, names }: { text: string; names: Record<string, string> }) {
  return (
    <p className="text-sm break-words whitespace-pre-wrap">
      {segments(text, names).map((part, index) =>
        part.kind === "text" ? (
          part.text
        ) : (
          <span key={`${part.id}-${String(index)}`} className="font-medium text-primary">
            @{part.name}
          </span>
        ),
      )}
    </p>
  );
}
