import type { ReactNode } from "react";
import styles from "./sky.module.css";

/**
 * The product's sign-in sky as a window's view: a sun by day and a moon by night over a ridge.
 * Whatever is passed as children stands between the disc and the ridge, so the ridge crosses
 * its lower edge. It is a picture only; the words beside it say what the page offers.
 */
export function Sky({ scene, children }: { scene: "open" | "close"; children?: ReactNode }) {
  return (
    <div className={styles.sky} data-scene={scene}>
      <div className={styles.haze} aria-hidden />
      <div className={styles.shade} aria-hidden />
      <div className={styles.orbit} aria-hidden>
        <div className={styles.sun} />
        <div className={styles.moon} />
      </div>
      {children === undefined ? null : <div className={styles.between}>{children}</div>}
      <div className={styles.ridge} aria-hidden />
    </div>
  );
}
