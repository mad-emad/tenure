import styles from "./day.module.css";
import page from "./page.module.css";
import { View } from "./shot";

/** One module at full size: Lina's attendance month, with the day her correction is about. */
export function Day() {
  return (
    <section className={styles.day} aria-labelledby="handover-day">
      <div className={styles.panel}>
        <div className={styles.words}>
          <h2 id="handover-day" className={page.h2}>
            Every day gets a label and its hours
          </h2>
          <p className={styles.text}>
            Lina forgot to check out on the 16th, so the day is marked Incomplete. Her correction is
            the other request in Mateo&apos;s approvals.
          </p>
        </div>
        <View
          name="linaAttendance"
          alt="Lina's attendance for December: a tile for each day with its hours, the 16th marked Incomplete, and her correction for that day listed as Waiting."
          focus={{ x: 380, y: 532, width: 1500, height: 668 }}
          narrow={{ x: 580, y: 770, width: 440, height: 352 }}
          mark={{ x: 692, y: 1012, width: 96, height: 95 }}
          className={styles.view}
        />
      </div>
    </section>
  );
}
