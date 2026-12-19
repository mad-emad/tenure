import { story } from "../facts";
import styles from "./page.module.css";
import { PeopleStage } from "./people-stage";

/** What "Try demo" gives: a company of invented people and three of them to enter as. */
export function People() {
  return (
    <section className={styles.section}>
      <div className={styles.wrap}>
        <div className={styles.head}>
          <h2 className={styles.title}>Enter as any of three people.</h2>
          <p className={styles.lead}>
            Try demo builds {story.organization} for you alone: {story.people} invented people with{" "}
            {story.attendanceDays} days of attendance and {story.leaveRequests} leave requests
            behind them.
          </p>
        </div>
        <PeopleStage />
      </div>
    </section>
  );
}
