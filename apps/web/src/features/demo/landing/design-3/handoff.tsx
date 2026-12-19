import { Face } from "../face";
import page from "./page.module.css";
import { Shot } from "./shot";
import { screens } from "./shots";
import styles from "./story.module.css";

/**
 * The request changes hands: the same two days of leave in the list of the person who asked and
 * in the list of the person who decides, side by side.
 */
export function Handoff() {
  return (
    <section className={page.section}>
      <div className={page.wrap}>
        <div className={page.head}>
          <h2 className={page.title}>A request goes to the person who decides.</h2>
          <p className={page.lead}>
            Lina asks for two days off in December. The request waits in her list and lands in
            Mateo&rsquo;s approvals, beside her attendance correction and Diego&rsquo;s expense.
          </p>
        </div>
        <div className={`${styles.figures} ${styles.pair}`}>
          <figure className={`${styles.figure} ${styles.sent}`} data-reveal>
            <figcaption className={styles.side}>
              <Face number={15} className={styles.face} />
              <span>Lina asks</span>
              <span>My leave</span>
            </figcaption>
            <Shot
              screen={screens.linaLeave}
              region={{ x: 1371, y: 168, width: 549 }}
              narrow={{ x: 1372, y: 246, width: 530 }}
              alt="Lina's requests: annual leave for Dec 29 to 30, 2026, two days, marked Waiting, above three approved requests."
              className={styles.frame}
            />
          </figure>
          <figure className={`${styles.figure} ${styles.received}`} data-reveal>
            <figcaption className={styles.side}>
              <Face number={14} className={styles.face} />
              <span>Mateo decides</span>
              <span>Approvals</span>
            </figcaption>
            <Shot
              screen={screens.mateoApprovals}
              region={{ x: 372, y: 150, width: 1190 }}
              narrow={{ x: 1052, y: 344, width: 520 }}
              alt="Mateo's approvals: Lina's attendance correction, Lina's annual leave for Dec 29 to 30, and Diego's expense of $149.00."
              className={styles.frame}
            />
          </figure>
        </div>
      </div>
    </section>
  );
}
