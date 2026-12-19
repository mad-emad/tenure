import { cn } from "@/lib/utils";
import { approvals } from "../facts";
import page from "./page.module.css";
import styles from "./rule.module.css";

// The requests grouped by who may decide them, in the order the product lists them.
const deciders = [...new Set(approvals.map(({ decidedBy }) => decidedBy))].map((decidedBy) => ({
  decidedBy,
  requests: approvals.filter((row) => row.decidedBy === decidedBy).map(({ request }) => request),
}));

/** Who may decide each kind of request, and the one rule above them all. */
export function Rule() {
  return (
    <section className={page.section} aria-labelledby="handover-rule">
      <div className={cn(page.inner, styles.rule)}>
        <div>
          <h2 id="handover-rule" className={page.h2}>
            Nobody decides their own request
          </h2>
          <p className={page.lead}>
            Mateo&apos;s own conference expense waits for someone else. Amara runs the organization
            and still cannot approve hers. The API enforces it for every kind of request.
          </p>
        </div>
        <div className={styles.groups}>
          {deciders.map(({ decidedBy, requests }) => (
            <div key={decidedBy}>
              <h3 className={styles.decider}>{decidedBy} decides</h3>
              <ul className={styles.requests}>
                {requests.map((request) => (
                  <li key={request}>{request}</li>
                ))}
              </ul>
            </div>
          ))}
        </div>
      </div>
    </section>
  );
}
