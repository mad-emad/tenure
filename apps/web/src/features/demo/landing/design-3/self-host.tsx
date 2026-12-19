import { Button } from "@/components/ui/button";
import { sourceUrl, stack } from "../facts";
import styles from "./ground.module.css";
import page from "./page.module.css";

// The README's own four lines ("Self-host it"), with the repository's address in the first.
const commands: readonly { run: string; note?: string }[] = [
  { run: `git clone ${sourceUrl} tenure && cd tenure` },
  { run: "cp .env.example .env", note: "# set the three passwords: openssl rand -hex 24" },
  { run: "docker compose up -d" },
  { run: 'docker compose logs api | grep "First-run setup"' },
];

/** Where it runs and what it is made of: the README's commands and the stack. */
export function SelfHost() {
  return (
    <section className={page.section}>
      <div className={`${page.wrap} ${styles.host}`}>
        <div className={styles.made}>
          <h2 className={page.title}>It runs on your own server.</h2>
          <p className={page.lead}>
            One repository with an ASP.NET Core API and a Next.js web app on PostgreSQL, started
            with one Docker Compose command.
          </p>
          <Button asChild variant="outline">
            <a href={sourceUrl} target="_blank" rel="noreferrer">
              Read the source
            </a>
          </Button>
        </div>
        <div className={styles.terminal}>
          <pre className="font-mono">
            {commands.map(({ run, note }) => (
              <code key={run}>
                {run}
                {note === undefined ? null : <span> {note}</span>}
              </code>
            ))}
          </pre>
          <p>
            Open http://localhost:3000, enter the setup code from the log, and create your
            organization and its first Admin.
          </p>
          <dl>
            {stack.map(({ part, made }) => (
              <div key={part}>
                <dt>{part}</dt>
                <dd>{made}</dd>
              </div>
            ))}
          </dl>
        </div>
      </div>
    </section>
  );
}
