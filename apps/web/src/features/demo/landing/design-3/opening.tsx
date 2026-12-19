import { demoNote, type LandingProps } from "../designs";
import { LandingActions } from "../landing-actions";
import styles from "./page.module.css";
import { Shot } from "./shot";
import { screens, whole } from "./shots";
import { Sky } from "./sky";

/**
 * The opening: the offer and the demo's button, beside one real screen. The screen's top edge is
 * the horizon of the sign-in page's sky, so the sun comes up behind the product.
 */
export function Opening({ hours, continueHref }: LandingProps) {
  return (
    <section className={styles.opening}>
      <div className={styles.pitch}>
        <h1>Open-source HR for the whole company</h1>
        <p className={styles.lead}>
          Attendance, leave, approvals, hiring and documents, on a server you run. The demo is a
          company of 56 invented people.
        </p>
        <div className={styles.actions}>
          <LandingActions continueHref={continueHref} className="w-full" />
          <p className={styles.note}>{demoNote(hours)}</p>
        </div>
      </div>
      <div className={styles.scene}>
        <Sky rises ridge className={styles.dawn} />
        <Shot
          eager
          screen={screens.linaLeave}
          region={whole}
          narrow={{ x: 376, y: 148, width: 880 }}
          alt="Tenure's leave page for Lina Haddad: 22.5 days of annual leave and 10 days of sick leave available, and her requests."
          className={styles.window}
        />
      </div>
    </section>
  );
}
