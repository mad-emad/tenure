import { craft } from "../facts";
import styles from "./ground.module.css";
import page from "./page.module.css";

/** How the code is kept honest: six checks the repository runs today. */
export function Craft() {
  return (
    <section className={page.section}>
      <div className={`${page.wrap} ${styles.craft}`}>
        <h2 className={page.title}>How the code is kept honest.</h2>
        <dl>
          {craft.map(({ name, line }) => (
            <div key={name}>
              <dt>{name}</dt>
              <dd>{line}</dd>
            </div>
          ))}
        </dl>
      </div>
    </section>
  );
}
