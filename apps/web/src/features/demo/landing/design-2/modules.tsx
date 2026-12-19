import { type ModuleGroup, modules } from "../facts";
import styles from "./modules.module.css";
import page from "./page.module.css";

const groups: readonly ModuleGroup[] = [...new Set(modules.map(({ group }) => group))];

/** Everything Tenure covers: the twenty modules, in the product's six groups. */
export function Modules() {
  return (
    <section className={page.section} aria-labelledby="handover-modules">
      <div className={page.inner}>
        <h2 id="handover-modules" className={page.h2}>
          Leave is one of twenty modules
        </h2>
        <p className={page.lead}>
          The sidebar shows a person only the areas they may see: Me for everyone, My team for
          anyone with a direct report, Organization for Admins.
        </p>
        <div className={styles.index}>
          {groups.map((group) => (
            <div key={group} className={styles.group}>
              <h3 className={styles.groupName}>{group}</h3>
              <dl className={styles.list}>
                {modules
                  .filter((module) => module.group === group)
                  .map(({ name, line }) => (
                    <div key={name}>
                      <dt className={styles.name}>{name}</dt>
                      <dd className={styles.line}>{line}</dd>
                    </div>
                  ))}
              </dl>
            </div>
          ))}
        </div>
      </div>
    </section>
  );
}
