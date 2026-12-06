// Mentions inside plain text (02-rules/cross-cutting.md X-81, X-83). The API stores a mention as
// `@[<employeeId>]`; people read and type `@Full Name`. These helpers convert between the two and
// find the `@query` being typed.

export type MentionPerson = { id: string; displayName: string };

const tokenPattern = /@\[([^\]\s]+)\]/g;

export type TextSegment =
  | { kind: "text"; text: string }
  | { kind: "mention"; id: string; name: string };

/** The stored text cut into plain runs and mentions, for display (names are current, X-83). */
export function segments(stored: string, names: Record<string, string>): TextSegment[] {
  const parts: TextSegment[] = [];
  let last = 0;
  for (const match of stored.matchAll(tokenPattern)) {
    const id = match[1] ?? "";
    if (match.index > last) {
      parts.push({ kind: "text", text: stored.slice(last, match.index) });
    }
    parts.push({ kind: "mention", id, name: names[id] ?? "Former colleague" });
    last = match.index + match[0].length;
  }
  if (last < stored.length) {
    parts.push({ kind: "text", text: stored.slice(last) });
  }
  return parts;
}

/** The stored text as a person edits it, with the mentions it contains. */
export function toDisplay(
  stored: string,
  names: Record<string, string>,
): { text: string; mentions: MentionPerson[] } {
  const mentions = new Map<string, MentionPerson>();
  const text = segments(stored, names)
    .map((part) => {
      if (part.kind === "text") {
        return part.text;
      }
      mentions.set(part.id, { id: part.id, displayName: part.name });
      return `@${part.name}`;
    })
    .join("");
  return { text, mentions: [...mentions.values()] };
}

/** The edited text with each chosen mention written back as its token; longest names first. */
export function toStored(text: string, mentions: MentionPerson[]): string {
  return mentions
    .toSorted((a, b) => b.displayName.length - a.displayName.length)
    .reduce(
      (result, person) => result.replaceAll(`@${person.displayName}`, `@[${person.id}]`),
      text,
    );
}

/** The `@query` the caret is in: after an `@` at the start or after a space, on one line. */
export function activeQuery(text: string, caret: number): { start: number; query: string } | null {
  const before = text.slice(0, caret);
  const at = before.lastIndexOf("@");
  if (at === -1) {
    return null;
  }
  const query = before.slice(at + 1);
  const precededBySpace = at === 0 || /\s/.test(before.charAt(at - 1));
  if (!precededBySpace || query.length > 40 || /[\n[]/.test(query) || /\s{2}/.test(query)) {
    return null;
  }
  return { start: at, query };
}

/** Replaces the `@query` from `start` to the caret with the chosen name and a space. */
export function insertMention(
  text: string,
  start: number,
  caret: number,
  name: string,
): { text: string; caret: number } {
  const inserted = `@${name} `;
  return {
    text: text.slice(0, start) + inserted + text.slice(caret),
    caret: start + inserted.length,
  };
}
