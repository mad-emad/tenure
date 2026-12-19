import { cn } from "@/lib/utils";
import { stack } from "../facts";
import styles from "./host.module.css";
import page from "./page.module.css";

// The repository README's own install steps, word for word; `note` is the README's comment.
const steps: readonly { command: string; note?: string }[] = [
  { command: "git clone <repository URL> tenure && cd tenure" },
  { command: "cp .env.example .env", note: "# set the three passwords: openssl rand -hex 24" },
  { command: "docker compose up -d" },
  { command: 'docker compose logs api | grep "First-run setup"' },
];

/** Where it runs: the README's install steps, and what the project is made of. */
export function Host() {
  return (
    <section className={page.section} aria-labelledby="handover-host">
      <div className={cn(page.inner, styles.host)}>
        <div className={styles.words}>
          <h2 id="handover-host" className={page.h2}>
            It runs on a server you own
          </h2>
          <p className={page.lead}>
            You need a server with Docker Engine and the Compose plugin. Tenure sends no telemetry
            and has no external sign-in provider.
          </p>
          <dl className={styles.stack}>
            {stack.map(({ part, made }) => (
              <div key={part} className={styles.part}>
                <dt>{part}</dt>
                <dd>{made}</dd>
              </div>
            ))}
          </dl>
        </div>
        <div className={styles.install}>
          <pre className={cn("font-mono", styles.commands)}>
            <code>
              {steps.map(({ command, note }) => (
                <span key={command} className={styles.step}>
                  {command}
                  {note === undefined ? null : <span className={styles.note}> {note}</span>}
                </span>
              ))}
            </code>
          </pre>
          <p className={styles.after}>
            Open http://localhost:3000, enter the setup code from the log, and create your
            organization and its first Admin.
          </p>
        </div>
      </div>
    </section>
  );
}
