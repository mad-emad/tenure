import page from "./page.module.css";
import { Shot } from "./shot";
import { screens } from "./shots";
import styles from "./story.module.css";

/** What an Admin has: the whole company as a tree, and the hiring that adds to it. */
export function Organization() {
  return (
    <section className={page.section}>
      <div className={`${page.wrap} ${styles.organization}`}>
        <div className={styles.account}>
          <h2 className={page.title}>An admin runs the whole organization.</h2>
          <p className={page.lead}>
            People, structure, policies, shifts, compensation, hiring, exits and the audit trail.
          </p>
        </div>
        <figure className={`${styles.figure} ${styles.whole}`} data-reveal>
          <Shot
            screen={screens.orgChart}
            region={{ x: 664, y: 385, width: 1052 }}
            narrow={{ x: 850, y: 400, width: 690 }}
            alt="The org chart of Northstar Labs: Sofia Lindqvist at the top, Hiroshi Yamamoto and the Finance team below her."
            className={styles.frame}
          />
          <figcaption className={styles.fact}>
            <strong>Org chart</strong>
            Reporting lines drawn as a tree. The manager is derived from the line, never assigned.
          </figcaption>
        </figure>
        <figure className={`${styles.figure} ${styles.detail}`} data-reveal>
          <Shot
            screen={screens.amaraHiring}
            region={{ x: 395, y: 336, width: 800 }}
            narrow={{ x: 395, y: 336, width: 590 }}
            alt="Hiring: Thandiwe Dlamini is hired as Data Analyst and Hana Kobayashi has accepted an offer as Account Executive."
            className={styles.frame}
          />
          <figcaption className={styles.fact}>
            <strong>Hiring</strong>
            Candidates, tasks and offers. An accepted offer becomes a person with one click.
          </figcaption>
        </figure>
      </div>
    </section>
  );
}
