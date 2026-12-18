import { ThemeToggle } from "@/components/shared/theme-toggle";
import { markPath } from "@/components/shared/wordmark";
import { cn } from "@/lib/utils";
import { GitHubLink } from "../../components/github-link";
import type { LandingProps } from "../designs";
import { bodoni } from "../fonts";
import { demoNote, LandingActions } from "../landing-actions";
import styles from "./cover.module.css";

// Landing design 4, "Cover": the landing page as the cover of a magazine. The name is the
// masthead, one of the demo's made-up people is the cover star, printed in halftone, the cover
// lines say what the product does, and "Try demo" is the sticker.

const coverLines = [
  { name: "Leave", line: "Ask for it, see who else is off, get an answer." },
  { name: "Hiring", line: "Candidates, offers and the tasks before a first day." },
  { name: "Praise", line: "Thanks, said where the whole team sees it." },
];

// The barcode's bars, as widths of ink and gap in turn, laid out once into rectangles.
const barWidths = [3, 1, 1, 2, 1, 3, 2, 1, 1, 1, 3, 2, 1, 2, 2, 1, 1, 3, 1, 1, 2, 3, 1, 2, 1, 1, 3];
const bars = barWidths.reduce<{ x: number; width: number }[]>((list, width, index) => {
  const x = barWidths.slice(0, index).reduce((sum, value) => sum + value, 0);
  return index % 2 === 0 ? [...list, { x, width }] : list;
}, []);
const barcodeWidth = barWidths.reduce((sum, value) => sum + value, 0);

function Barcode() {
  return (
    <svg viewBox={`0 0 ${String(barcodeWidth)} 20`} className={styles.barcode} aria-hidden>
      {bars.map(({ x, width }) => (
        <rect key={x} x={x} width={width} height="20" fill="currentColor" />
      ))}
    </svg>
  );
}

export function Cover({ hours, continueHref }: LandingProps) {
  return (
    <main className={cn(styles.page, bodoni.variable)}>
      <header className={styles.strip}>
        <p className={styles.kicker}>
          <svg viewBox="0 0 32 32" aria-hidden>
            <path d={markPath} fill="currentColor" />
          </svg>
          Open-source HR
        </p>
        <div className="flex items-center gap-1">
          <GitHubLink />
          <ThemeToggle variant="compact" />
        </div>
      </header>
      <p className={styles.masthead}>Tenure</p>
      <div className={styles.star} aria-hidden />
      <div className={styles.cta}>
        <LandingActions
          continueHref={continueHref}
          primaryClassName={styles.sticker}
          secondaryClassName={styles.secondary}
        />
      </div>
      <div className={styles.lead}>
        <h1 className={styles.title}>HR for the whole company.</h1>
        <p className={styles.sub}>
          Leave, attendance, pay, hiring and approvals. Open source, on a server you run.
        </p>
      </div>
      <ul className={styles.lines}>
        {coverLines.map(({ name, line }) => (
          <li key={name}>
            <strong>{name}</strong>
            {line}
          </li>
        ))}
      </ul>
      <footer className={styles.foot}>
        <div className={styles.price}>
          <Barcode />
          <p>{demoNote(hours)}</p>
        </div>
        <p className={styles.credit}>
          On the cover: Leila Farahani, product designer at the demo&rsquo;s made-up company.
        </p>
      </footer>
    </main>
  );
}
