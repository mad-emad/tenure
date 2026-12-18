import { cn } from "@/lib/utils";
import type { LandingProps } from "../designs";
import { fraunces, shantell } from "../fonts";
import { demoNote, LandingActions } from "../landing-actions";
import { LandingHeader } from "../landing-header";
import { DeskObjects } from "./desk-objects";
import styles from "./desk.module.css";

// Landing design 3, "Desk": the paper an HR desk runs on, laid out on a cutting mat and free to
// push around, under a headline that says what the product does with it.
export function Desk({ hours, continueHref }: LandingProps) {
  return (
    <main className={cn(styles.page, fraunces.variable, shantell.variable)}>
      <LandingHeader className={styles.header} />
      <div className={styles.pitch}>
        <h1 className={styles.title}>The paperwork, without the paper.</h1>
        <p className={styles.lead}>
          Leave requests, time cards, payslip previews, hiring and praise in one place. Open source,
          on a server you run.
        </p>
        <div className={styles.actions}>
          <LandingActions
            continueHref={continueHref}
            primaryClassName={styles.primary}
            secondaryClassName={styles.secondary}
          />
        </div>
        <p className={styles.note}>{demoNote(hours)}</p>
        <p className={styles.hint}>Go on, move things around.</p>
      </div>
      <DeskObjects />
    </main>
  );
}
