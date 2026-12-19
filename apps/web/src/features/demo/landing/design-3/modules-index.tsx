import { type ModuleGroup, modules } from "../facts";
import styles from "./ground.module.css";
import page from "./page.module.css";

const groups: readonly ModuleGroup[] = [...new Set(modules.map(({ group }) => group))];

/** Everything Tenure covers, as one index: small type after the page's largest. */
export function ModulesIndex() {
  return (
    <section className={page.section}>
      <div className={`${page.wrap} ${styles.index}`}>
        <div className={styles.indexHead}>
          <h2 className={page.title}>Everything it covers.</h2>
          <p className={page.lead}>
            {modules.length} modules, from a morning check-in to a last day.
          </p>
        </div>
        <div className={styles.groups}>
          {groups.map((group) => (
            <section key={group} className={styles.group}>
              <h3>{group}</h3>
              <dl>
                {modules
                  .filter((module) => module.group === group)
                  .map(({ name, line }) => (
                    <div key={name}>
                      <dt>{name}</dt>
                      <dd>{line}</dd>
                    </div>
                  ))}
              </dl>
            </section>
          ))}
        </div>
      </div>
    </section>
  );
}
