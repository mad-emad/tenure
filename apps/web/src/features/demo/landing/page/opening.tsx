import { cn } from "@/lib/utils";
import { demoNote, type LandingProps } from "../landing-props";
import { LandingActions } from "../landing-actions";
import { PeopleWindow } from "./people-window";
import { ScrollStage } from "./scroll-stage";
import styles from "./landing-page.module.css";
import story from "./story.module.css";

/**
 * The opening: the offer and the one action, on the night side of the sky. It stands on the dark
 * scene in both themes, so it takes the dark theme's tokens (the button turns white, as on the
 * sign-in page at night).
 */
export function Opening({ hours, continueHref }: LandingProps) {
  return (
    <section className={cn(styles.opening, styles.wrap, "dark")}>
      <div className={styles.pitch}>
        <h1>Open-source HR for the whole company</h1>
        <p>Attendance, leave, approvals, hiring and documents, on a server you run.</p>
        <div className={styles.actions}>
          <LandingActions continueHref={continueHref} className="w-full sm:w-auto sm:min-w-44" />
          <p className={styles.note}>{demoNote(hours)}</p>
        </div>
      </div>
    </section>
  );
}

/** The product itself, coming up over the foot of the opening: one window, three people. */
export function People() {
  return (
    <section className={cn(story.people, styles.wrap)}>
      <ScrollStage className={story.rise}>
        <PeopleWindow />
      </ScrollStage>
    </section>
  );
}
