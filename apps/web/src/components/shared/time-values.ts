// The parts of the time field (10-interface.md UI-75): an hour from 1 to 12, a minute and AM or
// PM, while the form holds the time as the API writes it, `HH:mm` on a 24-hour clock (API-62).

type Period = "AM" | "PM";

export type TimeParts = { hour: string; minute: string; period: Period };

const time = /^(\d{2}):(\d{2})/;

const pad = (value: number) => String(value).padStart(2, "0");

/** `HH:mm` as the field's parts; an empty or unreadable value gives empty parts in the morning. */
export function toParts(value: string | null | undefined): TimeParts {
  const match = time.exec(value ?? "");
  if (match === null) {
    return { hour: "", minute: "", period: "AM" };
  }
  const hours = Number(match[1]);
  const minutes = Number(match[2]);
  if (hours > 23 || minutes > 59) {
    return { hour: "", minute: "", period: "AM" };
  }
  return {
    hour: pad(hours % 12 === 0 ? 12 : hours % 12),
    minute: pad(minutes),
    period: hours < 12 ? "AM" : "PM",
  };
}

/** The parts as `HH:mm`, or null until the hour (1 to 12) and the minute (0 to 59) are whole. */
export function fromParts({ hour, minute, period }: TimeParts): string | null {
  if (!/^\d{1,2}$/.test(hour) || !/^\d{1,2}$/.test(minute)) {
    return null;
  }
  const h = Number(hour);
  const m = Number(minute);
  if (h < 1 || h > 12 || m > 59) {
    return null;
  }
  return `${pad((h % 12) + (period === "PM" ? 12 : 0))}:${pad(m)}`;
}

/**
 * One step up or down, wrapping at the ends as a clock does (12 to 1, 59 to 0). An empty part
 * starts at its first value going up and its last going down.
 */
export function stepPart(text: string, delta: 1 | -1, min: number, max: number): string {
  if (!/^\d{1,2}$/.test(text)) {
    return pad(delta === 1 ? min : max);
  }
  const span = max - min + 1;
  return pad(((((Number(text) - min + delta) % span) + span) % span) + min);
}

/**
 * What the person typed into a part: its last two digits, or only the last when two would pass
 * `max`. It is complete when no further digit could follow (two digits, or "7" in an hour),
 * so the focus moves on to the next part.
 */
export function typedPart(raw: string, max: number): { text: string; complete: boolean } {
  let text = raw.replaceAll(/\D/g, "").slice(-2);
  if (text.length === 2 && Number(text) > max) {
    text = text.slice(-1);
  }
  return { text, complete: text.length === 2 || (text !== "" && Number(text) * 10 > max) };
}

/** A part as it rests once the person leaves it: two digits, or empty when it cannot be one. */
export function settledPart(text: string, min: number, max: number): string {
  if (!/^\d{1,2}$/.test(text)) {
    return "";
  }
  const value = Number(text);
  return value < min || value > max ? "" : pad(value);
}

/**
 * A whole time pasted or typed at once into the hour, such as "930", "17:45" or "9:30 pm", as the
 * field's parts; null when it is not one. A 24-hour time takes its period from the hour.
 */
export function readTime(raw: string): TimeParts | null {
  const digits = raw.replaceAll(/\D/g, "");
  if (digits.length < 3 || digits.length > 4) {
    return null;
  }
  const hours = Number(digits.slice(0, -2));
  const minutes = Number(digits.slice(-2));
  if (hours > 23 || minutes > 59) {
    return null;
  }
  const said = /p/i.test(raw) ? "PM" : /a/i.test(raw) ? "AM" : null;
  if (hours > 12 || hours === 0) {
    return said === null ? toParts(`${pad(hours)}:${pad(minutes)}`) : null;
  }
  return { hour: pad(hours), minute: pad(minutes), period: said ?? "AM" };
}
