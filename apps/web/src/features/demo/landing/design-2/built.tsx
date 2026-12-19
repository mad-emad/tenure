import { cn } from "@/lib/utils";
import { GitHubLink } from "../../components/github-link";
import { craft } from "../facts";
import styles from "./built.module.css";
import page from "./page.module.css";

/** How the code is kept honest: the checks the repository runs today. */
export function Built() {
  return (
    <section className={page.section} aria-labelledby="handover-built">
      <div className={cn(page.inner, styles.built)}>
        <div>
          <h2 id="handover-built" className={page.h2}>
            The repository checks its own rules
          </h2>
          <p className={page.lead}>Each of these is a check that exists in the code today.</p>
          <div className={styles.source}>
            <GitHubLink />
          </div>
        </div>
        <dl className={styles.checks}>
          {craft.map(({ name, line }) => (
            <div key={name} className={styles.check}>
              <dt className={styles.name}>{name}</dt>
              <dd className={styles.line}>{line}</dd>
            </div>
          ))}
        </dl>
      </div>
    </section>
  );
}
