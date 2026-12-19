import { cn } from "@/lib/utils";
import styles from "./sky.module.css";

/**
 * The sign-in page's sky: the sun by day, the moon and stars in the dark theme. It fills its
 * nearest positioned parent and is decoration only. `ridge` adds the dune in front of the sun;
 * `rises` plays the sunrise once when the page loads.
 */
export function Sky({
  ridge = false,
  rises = false,
  className,
}: {
  ridge?: boolean;
  rises?: boolean;
  className?: string;
}) {
  return (
    <div aria-hidden className={cn(styles.sky, rises && styles.rises, className)}>
      <div className={styles.haze} />
      <div className={styles.sun} />
      <div className={styles.moon} />
      {ridge ? <div className={styles.ridge} /> : null}
    </div>
  );
}
