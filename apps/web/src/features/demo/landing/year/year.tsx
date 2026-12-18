import type { LandingProps } from "../designs";
import { demoNote, LandingActions } from "../landing-actions";
import { LandingHeader } from "../landing-header";
import { YearCanvas } from "./year-canvas";
import styles from "./year.module.css";

// Landing design 2, "Year": the pitch is a picture of what the product keeps. A made-up year of
// the demo's made-up company fills the page, one row a person and one square a day.
export function Year({ hours, continueHref }: LandingProps) {
  return (
    <main className={styles.page}>
      <LandingHeader className={styles.header} />
      <div className={styles.pitch}>
        <h1 className={styles.title}>A year at a company of 56, on one screen.</h1>
        <div className={styles.side}>
          <p className={styles.lead}>
            Every row is a person, every square a day: worked, on leave, off sick. Tenure keeps that
            record for your company. Open source, on a server you run.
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
      </div>
      <YearCanvas />
      <p className={styles.credit}>
        The year is made up, like the company in the demo. Point at a square to read its day.
      </p>
    </main>
  );
}
