import { cn } from "@/lib/utils";
import type { LandingProps } from "../designs";
import { martian } from "../fonts";
import { demoNote, LandingActions } from "../landing-actions";
import { LandingHeader } from "../landing-header";
import styles from "./blueprint.module.css";
import { Drawing } from "./drawing";
import { Lens } from "./lens";

// Landing design 5, "Blueprint": open source means the plans come with the building. The page is
// a drawing sheet: the product drawn as a plan, a glass that shows it as built, and a title block
// that says what it is made of and how to start it.

const parts = [
  "Check in and out, from any device.",
  "Leave balances, and a request in a few taps.",
  "Every approval that waits on you, in one list.",
  "Who is off and when, for the whole team.",
];

const block = [
  { name: "Licence", value: "MIT" },
  { name: "Made of", value: "PostgreSQL, ASP.NET Core, Next.js" },
  { name: "To build", value: "docker compose up -d" },
];

export function Blueprint({ hours, continueHref }: LandingProps) {
  return (
    <main className={cn(styles.page, martian.variable)}>
      <div className={styles.sheet}>
        <LandingHeader className={styles.header} />
        <div className={styles.pitch}>
          <h1 className={styles.title}>Open-source HR. Plans included.</h1>
          <p className={styles.lead}>
            Leave, attendance, pay, hiring and approvals for the whole company. The code is open,
            and it runs on a server you own.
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
        <figure className={styles.figure}>
          <Lens plan={<Drawing built={false} />} built={<Drawing built />} />
          <figcaption className={styles.caption}>
            <span>Home, as drawn. Under the glass, as built.</span>
            <ol className={styles.parts}>
              {parts.map((part) => (
                <li key={part}>{part}</li>
              ))}
            </ol>
          </figcaption>
        </figure>
        <dl className={styles.block}>
          {block.map(({ name, value }) => (
            <div key={name}>
              <dt>{name}</dt>
              <dd>{value}</dd>
            </div>
          ))}
        </dl>
      </div>
    </main>
  );
}
