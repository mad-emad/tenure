import type { ReactNode } from "react";
import { markPath } from "@/components/shared/wordmark";
import { cn } from "@/lib/utils";
import styles from "./blueprint.module.css";

// The product's Home, drawn once and dressed twice: as a plan (outlines, hatching and bars where
// words go) and as built (the app's own colours and words). The classes say what each shape is;
// the stylesheet decides how the plan and the built product show it.

type WordsProps = { at: [x: number, y: number]; width: number; size?: number; tone?: string };

/** A run of words: a bar on the plan, the words themselves once built. */
function Words({
  at: [x, y],
  width,
  size = 12,
  tone,
  children,
}: WordsProps & { children: string }) {
  return (
    <g className={tone ?? styles.strong}>
      <rect
        className={styles.bar}
        x={x}
        y={y + size * 0.14}
        width={width}
        height={size * 0.72}
        rx="2"
      />
      <text className={styles.label} x={x} y={y + size * 0.86} fontSize={size}>
        {children}
      </text>
    </g>
  );
}

const nav = ["Home", "My team", "Leave", "Attendance", "Pay", "Directory", "Org chart", "Praise"];

function Sidebar() {
  return (
    <g>
      <rect className={styles.pane} x="1" y="1" width="199" height="598" rx="13" />
      <line className={styles.rule} x1="200" y1="0" x2="200" y2="600" />
      <path className={styles.mark} d={markPath} transform="translate(22 18) scale(0.8)" />
      <Words at={[56, 23]} width={62} size={16}>
        Tenure
      </Words>
      <rect className={styles.active} x="12" y="74" width="176" height="36" rx="8" />
      {nav.map((name, index) => (
        <g key={name} transform={`translate(0 ${String(84 + index * 40)})`}>
          <rect className={styles.icon} x="24" y="0" width="16" height="16" rx="4" />
          <Words
            at={[52, 1]}
            width={38 + name.length * 5}
            size={13}
            tone={index === 0 ? styles.strong : styles.soft}
          >
            {name}
          </Words>
        </g>
      ))}
    </g>
  );
}

function TopBar() {
  return (
    <g>
      <line className={styles.rule} x1="200" y1="56" x2="960" y2="56" />
      <rect className={styles.field} x="224" y="14" width="300" height="28" rx="8" />
      <Words at={[238, 21]} width={52} tone={styles.soft}>
        Search
      </Words>
      <circle className={styles.face} cx="920" cy="28" r="14" />
      <Words at={[224, 86]} width={236} size={22}>
        Good morning, Amara
      </Words>
      <Words at={[224, 118]} width={150} tone={styles.soft}>
        Three things need you today
      </Words>
    </g>
  );
}

function Card({
  x,
  y,
  width,
  height,
  title,
  children,
}: {
  x: number;
  y: number;
  width: number;
  height: number;
  title: string;
  children: ReactNode;
}) {
  return (
    <g>
      <rect className={styles.card} x={x} y={y} width={width} height={height} rx="12" />
      <Words at={[x + 20, y + 18]} width={title.length * 6.4} tone={styles.soft}>
        {title}
      </Words>
      {children}
    </g>
  );
}

const approvals = ["Hannah, annual leave", "Yusuf, expense claim", "Leila, loan request"];

function Cards() {
  return (
    <g>
      <Card x={224} y={150} width={224} height={140} title="Attendance">
        <Words at={[244, 190]} width={84} size={26}>
          08:52
        </Words>
        <Words at={[340, 201]} width={66} tone={styles.soft}>
          checked in
        </Words>
        <rect className={styles.accent} x="244" y="240" width="112" height="32" rx="8" />
        <Words at={[266, 250]} width={68} tone={styles.onAccent}>
          Check out
        </Words>
      </Card>
      <Card x={464} y={150} width={224} height={140} title="Annual leave">
        <Words at={[484, 190]} width={98} size={26}>
          12 days
        </Words>
        <Words at={[484, 226]} width={92} tone={styles.soft}>
          left this year
        </Words>
        <rect className={styles.track} x="484" y="258" width="184" height="8" rx="4" />
        <rect className={styles.leaveA} x="484" y="258" width="112" height="8" rx="4" />
      </Card>
      <Card x={704} y={150} width={232} height={140} title="Approvals">
        {approvals.map((line, index) => (
          <g key={line} transform={`translate(0 ${String(190 + index * 31)})`}>
            <circle className={styles.face} cx="733" cy="9" r="9" />
            <Words at={[750, 3]} width={line.length * 5.6}>
              {line}
            </Words>
            <rect className={styles.tick} x="896" y="-1" width="20" height="20" rx="6" />
          </g>
        ))}
      </Card>
    </g>
  );
}

const calendar = { x: 372, y: 372, column: 38.857, row: 36 };
const team = ["Amara", "Hannah", "Yusuf", "Leila", "Oliver"];
// Time off on the team calendar: the row, the first day, how many days, and which kind.
const leave = [
  { id: "a", row: 0, from: 1, days: 3, kind: styles.leaveA },
  { id: "b", row: 1, from: 7, days: 5, kind: styles.leaveA },
  { id: "c", row: 2, from: 3, days: 1, kind: styles.leaveC },
  { id: "d", row: 2, from: 10, days: 2, kind: styles.leaveA },
  { id: "e", row: 3, from: 8, days: 2, kind: styles.leaveB },
  { id: "f", row: 4, from: 0, days: 2, kind: styles.leaveB },
];
const weekends = [5, 12];

function Calendar() {
  const { x, y, column, row } = calendar;
  return (
    <Card x={224} y={310} width={712} height={266} title="Team calendar">
      {weekends.map((day) => (
        <rect
          key={day}
          className={styles.weekend}
          x={x + day * column}
          y={y}
          width={column * 2}
          height={row * 5}
        />
      ))}
      {team.map((name, index) => (
        <g key={name} transform={`translate(0 ${String(y + index * row)})`}>
          <line className={styles.grid} x1="244" y1="0" x2="916" y2="0" />
          <circle className={styles.face} cx="253" cy="18" r="9" />
          <Words at={[270, 12]} width={name.length * 7}>
            {name}
          </Words>
        </g>
      ))}
      {leave.map(({ id, row: line, from, days, kind }) => (
        <rect
          key={id}
          className={kind}
          x={x + from * column + 3}
          y={y + line * row + 7}
          width={days * column - 6}
          height="22"
          rx="11"
        />
      ))}
    </Card>
  );
}

const balloons = [
  { number: 1, x: 224, y: 150 },
  { number: 2, x: 464, y: 150 },
  { number: 3, x: 704, y: 150 },
  { number: 4, x: 224, y: 310 },
];

function Balloons() {
  return (
    <g className={styles.balloons}>
      {balloons.map(({ number, x, y }) => (
        <g key={number} transform={`translate(${String(x)} ${String(y)})`}>
          <circle r="13" />
          <text y="4.5" textAnchor="middle" fontSize="12">
            {number}
          </text>
        </g>
      ))}
    </g>
  );
}

/** The drawing, as the plan or as built. A picture: the page's text says what it shows. */
export function Drawing({ built }: { built: boolean }) {
  return (
    <svg
      viewBox="0 0 960 600"
      className={cn(styles.svg, built ? styles.built : styles.plan)}
      aria-hidden
    >
      {built ? null : (
        <defs>
          <pattern
            id="hatch"
            width="6"
            height="6"
            patternUnits="userSpaceOnUse"
            patternTransform="rotate(45)"
          >
            <line className={styles.hatch} x1="0" y1="0" x2="0" y2="6" />
          </pattern>
        </defs>
      )}
      <rect className={styles.window} x="1" y="1" width="958" height="598" rx="13" />
      <Sidebar />
      <TopBar />
      <Cards />
      <Calendar />
      <Balloons />
    </svg>
  );
}
