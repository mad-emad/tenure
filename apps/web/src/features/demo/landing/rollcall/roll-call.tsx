import { cn } from "@/lib/utils";
import type { LandingProps } from "../designs";
import { bricolage } from "../fonts";
import { demoNote, LandingActions } from "../landing-actions";
import { LandingHeader } from "../landing-header";
import { type RosterPerson, roster, tenureOf } from "../roster";
import styles from "./roll-call.module.css";

// Landing design 1, "Roll call": the demo's made-up company is the pitch. Its 56 people drift
// past as a wall of portraits, a few of them wearing what the product knows about their day.

type Tone = "in" | "leave" | "sick" | "cheer" | "ask" | "new";

// What a few people are up to today, by roster number: the kinds of things the product tracks.
const today = new Map<number, { label: string; tone: Tone }>([
  [2, { label: "In since 08:52", tone: "in" }],
  [14, { label: "2 to approve", tone: "ask" }],
  [15, { label: "Off Thursday", tone: "leave" }],
  [19, { label: "3 years today", tone: "cheer" }],
  [24, { label: "First week", tone: "new" }],
  [28, { label: "First day", tone: "new" }],
  [33, { label: "Birthday", tone: "cheer" }],
  [41, { label: "Half day", tone: "leave" }],
  [46, { label: "In since 09:10", tone: "in" }],
  [52, { label: "Sick leave", tone: "sick" }],
]);

const columnCount = 4;
const sheet = { columns: 8, rows: 7 };

// The roster dealt into four columns, in an order that mixes the departments. Each column holds
// its people twice, so its loop has no seam.
const mixed = roster.toSorted((a, b) => ((a.number * 37) % 56) - ((b.number * 37) % 56));
const columns = ["first", "second", "third", "fourth"].map((id, column) => {
  const people = mixed.filter((_person, index) => index % columnCount === column);
  return {
    id,
    tiles: [
      ...people.map((person) => ({ key: `${String(person.number)}-a`, person })),
      ...people.map((person) => ({ key: `${String(person.number)}-b`, person })),
    ],
  };
});

/** Where a person's picture sits on the sheet of 56, as a background position. */
function pictureAt(number: number): string {
  const index = number - 1;
  const x = ((index % sheet.columns) / (sheet.columns - 1)) * 100;
  const y = (Math.floor(index / sheet.columns) / (sheet.rows - 1)) * 100;
  return `${x.toFixed(3)}% ${y.toFixed(3)}%`;
}

function Tile({ person }: { person: RosterPerson }) {
  const status = today.get(person.number);
  return (
    <li className={styles.tile}>
      <span className={styles.face} style={{ backgroundPosition: pictureAt(person.number) }} />
      {status === undefined ? null : (
        <span className={styles.status} data-tone={status.tone}>
          {status.label}
        </span>
      )}
      <span className={styles.caption}>
        <span className={styles.name}>{person.name}</span>
        <span>{person.title}</span>
        <span className={styles.tenure}>{tenureOf(person)}</span>
      </span>
    </li>
  );
}

// The wall is a picture of the company, not content: the page's text says who they are.
function Wall() {
  return (
    <div className={styles.wall} aria-hidden>
      {columns.map(({ id, tiles }) => (
        <ul key={id} className={styles.column}>
          {tiles.map(({ key, person }) => (
            <Tile key={key} person={person} />
          ))}
        </ul>
      ))}
    </div>
  );
}

export function RollCall({ hours, continueHref }: LandingProps) {
  return (
    <main className={cn(styles.page, bricolage.variable)}>
      <div className={styles.text}>
        <LandingHeader className={styles.header} />
        <div className={styles.pitch}>
          <h1 className={styles.title}>Everyone&rsquo;s here.</h1>
          <p className={styles.lead}>
            Leave, attendance, pay, hiring and approvals for the whole company. Open source, on a
            server you run.
          </p>
          <div className={styles.actions}>
            <LandingActions
              continueHref={continueHref}
              primaryClassName={styles.primary}
              secondaryClassName={styles.secondary}
            />
          </div>
          <p className={styles.note}>{demoNote(hours)}</p>
        </div>
        <p className={styles.credit}>Pictured: the demo&rsquo;s made-up company, all 56 of them.</p>
      </div>
      <Wall />
    </main>
  );
}
