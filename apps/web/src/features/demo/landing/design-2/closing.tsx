import { cn } from "@/lib/utils";
import { type LandingProps, demoNote } from "../designs";
import { Face } from "../face";
import { personas } from "../facts";
import { LandingActions } from "../landing-actions";
import styles from "./closing.module.css";
import page from "./page.module.css";
import { Sky } from "./sky";

/** The close: the opening's sky again, the three people, and the one action. */
export function Closing({ hours, continueHref }: LandingProps) {
  return (
    <section className={styles.closing} aria-labelledby="handover-close">
      <div className={styles.window}>
        <Sky scene="close" />
      </div>
      <div className={cn(page.onSky, styles.words)}>
        <div className={styles.faces}>
          {personas.map(({ number, key }) => (
            <Face key={key} number={number} className={styles.face} />
          ))}
        </div>
        <h2 id="handover-close" className={styles.title}>
          Walk in as Lina, Mateo or Amara
        </h2>
        <p className={styles.text}>
          Three seats in the same company. Switch between them from the bar at the top.
        </p>
        <div className={styles.actions}>
          <LandingActions continueHref={continueHref} className={styles.action} />
          <p className={styles.note}>{demoNote(hours)}</p>
        </div>
      </div>
    </section>
  );
}
