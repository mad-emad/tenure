import { cn } from "@/lib/utils";
import styles from "./sky.module.css";

/**
 * The brand's sky as this page uses it: `dawn` opens the page with the disc on the ridge, `day`
 * closes it with the disc risen on the other side. It is a picture behind words, so it is hidden
 * from assistive technology; the box around it gives it a size and a corner.
 */
export function Sky({ phase }: { phase: "dawn" | "day" }) {
  return (
    <div aria-hidden className={cn(styles.sky, phase === "day" && styles.day)}>
      <div className={styles.haze} />
      <div className={styles.orb}>
        <div className={styles.sun} />
        <div className={styles.moon} />
      </div>
      <div className={styles.ridge} />
      {phase === "dawn" ? <div className={styles.dawnLight} /> : null}
    </div>
  );
}
