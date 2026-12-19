import { cn } from "@/lib/utils";
import { Face } from "../face";
import { amara, mateo } from "./people";
import { Pan, SeenStage } from "./scroll-stage";
import { Crop } from "./shot";
import type { Region } from "./shots";
import base from "./landing-page.module.css";
import styles from "./story.module.css";

// The same request on both screens, and the parts of the screens that hold it. All three parts
// are 508 picture pixels high, so side by side at one scale they start and end on one line.
const requestInList: Region = [1404, 340, 450, 78];
const requestInTable: Region = [397, 522, 1467, 88];
const herRequests: Region = [1380, 250, 498, 508];
const herLeavePage: Region = [383, 250, 1495, 508];
const hisApprovals: Region = [383, 265, 1495, 508];

/**
 * One request on both sides: Amara's own list, where it waits, and Mateo's approvals, where it has
 * arrived. The two rows are the same request, so each gets the same ring, hers first.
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
          {/* Beside the table she has her list alone; above it, the whole row of her leave page. */}
          <Crop
            name="amara-leave"
            region={herRequests}
            mark={requestInList}
            className={styles.alone}
          />
          <Crop
            name="amara-leave"
            region={herLeavePage}
            mark={requestInList}
            className={styles.inRow}
          />
          <figcaption>
            <Face number={amara.number} className={styles.avatar} />
            <span>
              <b>Amara Okafor</b> sees it under My requests, waiting.
            </span>
          </figcaption>
        </figure>
        <figure>
          <Pan className={styles.pan} label="Mateo's approvals">
            <Crop name="mateo-approvals" region={hisApprovals} mark={requestInTable} />
          </Pan>
          <figcaption>
            <Face number={mateo.number} className={styles.avatar} />
            <span>
              <b>Mateo Fern&aacute;ndez</b> finds it in Approvals, with the dates and who asked.
            </span>
          </figcaption>
        </figure>
        {/* Where the two stand side by side, a line runs from her row to his. */}
        <svg aria-hidden className={styles.link} viewBox="0 0 42 100" preserveAspectRatio="none">
          <path d="M0 0H18Q24 0 24 6V94Q24 100 30 100H42" pathLength={1} />
        </svg>
      </SeenStage>
    </section>
  );
}
