import { Face } from "../face";
import { approvals } from "../facts";
import styles from "./story.module.css";

/** The approval rule, as the page's one statement, with who may decide each kind of request. */
export function Rule() {
  return (
    <section className={`dark ${styles.rule}`}>
      <h2 className={styles.statement}>Nobody decides their own request.</h2>
      <div className={styles.ruleBody}>
        <ul className={styles.blocked}>
          <li>
            <Face number={14} className={styles.face} />
            Mateo&rsquo;s own conference expense waits for someone else.
          </li>
          <li>
            <Face number={2} className={styles.face} />
            Amara runs the organization and still cannot approve her own requests.
          </li>
        </ul>
        <dl className={styles.deciders}>
          {approvals.map(({ request, decidedBy }) => (
            <div key={request}>
              <dt>{request}</dt>
              <dd>{decidedBy}</dd>
            </div>
          ))}
        </dl>
      </div>
    </section>
  );
}
