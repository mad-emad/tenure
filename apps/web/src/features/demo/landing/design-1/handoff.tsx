import { cn } from "@/lib/utils";
import { Face } from "../face";
import { approvals } from "../facts";
import { amara, lina, mateo } from "./people";
import { SeenStage } from "./scroll-stage";
import { Crop } from "./shot";
import base from "./design-1.module.css";
import styles from "./story.module.css";

/**
 * One request on both sides: Amara's own list, where it waits, and Mateo's approvals, where it has
 * arrived. The two rows are the same request, so they share a line and a ring.
 */
export function Handoff() {
  return (
    <section className={base.section}>
      <div className={cn(base.wrap, base.head)}>
        <h2 className={base.title}>A request goes to the person who decides it.</h2>
        <p className={base.lead}>
          Amara asks for two days of annual leave. Her list shows it waiting, and it is already in
          her manager&rsquo;s approvals.
        </p>
      </div>
      <SeenStage className={cn(base.wrap, styles.pair)}>
        <figure>
          <Crop name="amara-leave" region={[1380, 250, 498, 508]} mark={[1404, 340, 450, 78]} />
          <figcaption>
            <Face number={amara.number} className={styles.avatar} />
            <span>
              <b>Amara Okafor</b> sees it under My requests, waiting.
            </span>
          </figcaption>
        </figure>
        <figure>
          <div className={styles.pan}>
            <Crop
              name="mateo-approvals"
              region={[383, 351, 1495, 366]}
              mark={[397, 522, 1196, 90]}
            />
          </div>
          <figcaption>
            <Face number={mateo.number} className={styles.avatar} />
            <span>
              <b>Mateo Fern&aacute;ndez</b> finds it in Approvals, with the dates and who asked.
            </span>
          </figcaption>
        </figure>
      </SeenStage>
    </section>
  );
}

const byManager = approvals.filter(({ decidedBy }) => decidedBy.startsWith("Manager"));
const byAdmin = approvals.filter(({ decidedBy }) => !decidedBy.startsWith("Manager"));

function Deciders({ heading, requests }: { heading: string; requests: typeof approvals }) {
  return (
    <div>
      <h3>{heading}</h3>
      <ul>
        {requests.map(({ request }) => (
          <li key={request}>{request}</li>
        ))}
      </ul>
    </div>
  );
}

/**
 * The rule the product is built round, said once at the page's largest size, with the two people
 * in the demo it stops and the list of who decides what.
 */
export function Rule() {
  return (
    <section className={cn(styles.rule, "dark")}>
      <div className={base.wrap}>
        <h2 className={styles.statement}>Nobody decides their own request.</h2>
        <div className={styles.ruleBody}>
          <ul className={styles.cases}>
            <li>
              <Face number={mateo.number} className={styles.avatar} />
              <span>
                Mateo approves his team&rsquo;s requests. His own conference expense waits for
                someone else.
              </span>
            </li>
            <li>
              <Face number={lina.number} className={styles.avatar} />
              <span>Lina runs the organization, and still cannot approve her own requests.</span>
            </li>
          </ul>
          <div className={styles.deciders}>
            <Deciders heading="Decided by a manager or an Admin" requests={byManager} />
            <Deciders heading="Decided by an Admin" requests={byAdmin} />
          </div>
        </div>
      </div>
    </section>
  );
}
