import type { CSSProperties } from "react";
import people from "./assets/people.webp";
import { roster } from "./roster";

// The demo's 40 portraits are one sheet, eight across and five down, in roster order (roster.ts).
const sheet = { columns: 8, rows: 5 };

/**
 * Where a person's picture sits on the sheet, as a background position. Roster numbers have gaps,
 * so the place is the person's place in the list; a number with no picture shows the first one.
 */
export function facePosition(number: number): string {
  const index = Math.max(
    roster.findIndex((person) => person.number === number),
    0,
  );
  const x = ((index % sheet.columns) / (sheet.columns - 1)) * 100;
  const y = (Math.floor(index / sheet.columns) / (sheet.rows - 1)) * 100;
  return `${x.toFixed(3)}% ${y.toFixed(3)}%`;
}

/** The inline style that paints a person's picture on any box; the box sets its own size. */
function faceStyle(number: number): CSSProperties {
  return {
    backgroundImage: `url(${people.src})`,
    backgroundSize: `${String(sheet.columns * 100)}% ${String(sheet.rows * 100)}%`,
    backgroundPosition: facePosition(number),
    backgroundRepeat: "no-repeat",
  };
}

/**
 * One of the 40 portraits by roster number. It is a picture beside the person's name, never the
 * only way to tell who it is, so it is hidden from assistive technology; the caller's class gives
 * it a size and a shape.
 */
export function Face({ number, className }: { number: number; className: string | undefined }) {
  return <span aria-hidden className={className} style={faceStyle(number)} />;
}
