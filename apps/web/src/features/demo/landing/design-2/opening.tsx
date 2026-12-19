import { cn } from "@/lib/utils";
import { demoNote, type LandingProps } from "../designs";
import { LandingActions } from "../landing-actions";
import { OpeningStage } from "./opening-stage";
import styles from "./opening.module.css";
import page from "./page.module.css";
import { Screen } from "./shot";
import { Sky } from "./sky";

/** The opening: what Tenure is, the one action, and its home page rising over the ridge. */
export function Opening({ hours, continueHref }: LandingProps) {
  return (
    <section className={styles.opening} aria-labelledby="handover-title">
      <OpeningStage className={styles.window}>
        <Sky scene="open">
          <div className={styles.exhibit}>
            <Screen
              name="linaHome"
              alt="Tenure's home page for Lina Haddad: today's check-in, her two waiting requests, announcements and leave balances."
              eager
              className={styles.screen}
            />
          </div>
        </Sky>
      </OpeningStage>
      <div className={cn(page.onSky, styles.lede)}>
        <h1 id="handover-title" className={styles.title}>
          Open-source HR for the whole company
        </h1>
        <p className={styles.context}>
          Leave, attendance, pay, hiring and approvals, on a server you run.
        </p>
        <div className={styles.actions}>
          <LandingActions continueHref={continueHref} className={styles.action} />
          <p className={styles.note}>{demoNote(hours)}</p>
        </div>
      </div>
    </section>
  );
}
