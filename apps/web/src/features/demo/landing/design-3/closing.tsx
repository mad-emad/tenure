import { demoNote, type LandingProps } from "../designs";
import { Face } from "../face";
import { personas } from "../facts";
import { LandingActions } from "../landing-actions";
import styles from "./closing.module.css";
import { Sky } from "./sky";
import { Sunrise } from "./sunrise";

/**
 * The closing: the sign-in page's whole scene, with the three people brought back beside the
 * demo's button. The sun climbs over the dune as the panel scrolls into view.
 */
export function Closing({ hours, continueHref }: LandingProps) {
  return (
    <Sunrise className={styles.closing}>
      <Sky ridge className={styles.scene} />
      <div className={`dark ${styles.invite}`}>
        <div className={styles.faces}>
          {personas.map(({ number, key }) => (
            <Face key={key} number={number} className={styles.face} />
          ))}
        </div>
        <h2>Try it as Lina, Mateo or Amara.</h2>
        <div className={styles.actions}>
          <LandingActions continueHref={continueHref} className="w-full" />
          <p>{demoNote(hours)}</p>
        </div>
      </div>
    </Sunrise>
  );
}
