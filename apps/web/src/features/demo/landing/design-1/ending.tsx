import { Wordmark } from "@/components/shared/wordmark";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";
import { GitHubLink } from "../../components/github-link";
import { demoNote, type LandingProps } from "../landing-props";
import { Face } from "../face";
import { craft, sourceUrl, stack } from "../facts";
import { LandingActions } from "../landing-actions";
import { amara, lina, mateo } from "./people";
import { Sky } from "./sky";
import styles from "./design-1.module.css";
import show from "./showcase.module.css";

// The README's own four commands, each with what the README says about it.
const steps: readonly { does: string; command: string }[] = [
  { does: "Get the code.", command: "git clone <repository URL> tenure && cd tenure" },
  {
    does: "Set the three passwords: openssl rand -hex 24.",
    command: "cp .env.example .env",
  },
  { does: "Start it.", command: "docker compose up -d" },
  {
    does: "Read the setup code from the log.",
    command: 'docker compose logs api | grep "First-run setup"',
  },
];

/** Running it yourself: what the README asks for, in the README's words. */
export function SelfHost() {
  return (
    <section className={cn(styles.section, styles.wrap, show.host)}>
      <div className={show.hostText}>
        <h2 className={styles.title}>Run it on your own server.</h2>
        <p className={styles.lead}>You need a server with Docker Engine and the Compose plugin.</p>
        <dl className={show.stack}>
          {stack.map(({ part, made }) => (
            <div key={part}>
              <dt>{part}</dt>
              <dd>{made}</dd>
            </div>
          ))}
        </dl>
      </div>
      <div>
        <ol className={show.steps}>
          {steps.map(({ does, command }) => (
            <li key={command}>
              <span className={styles.small}>{does}</span>
              <code>{command}</code>
            </li>
          ))}
        </ol>
        <p className={show.after}>
          Open http://localhost:3000, enter the setup code from the log, and create your
          organization and its first Admin.
        </p>
      </div>
    </section>
  );
}

/** How the repository keeps itself honest, and where to read it. */
export function Craft() {
  return (
    <section className={cn(styles.section, styles.wrap)}>
      <div className={styles.head}>
        <h2 className={styles.title}>How the code is kept honest.</h2>
        <p className={styles.lead}>Checks that exist in the repository today.</p>
      </div>
      <dl className={show.craft}>
        {craft.map(({ name, line }) => (
          <div key={name}>
            <dt>{name}</dt>
            <dd>{line}</dd>
          </div>
        ))}
      </dl>
      <Button asChild variant="outline" className={show.source}>
        <a href={sourceUrl} target="_blank" rel="noreferrer">
          Read the source on GitHub
        </a>
      </Button>
    </section>
  );
}

/** The page ends where it began, in daylight: the same offer, with the three people to try. */
export function Close({ hours, continueHref }: LandingProps) {
  return (
    <section className={styles.close}>
      <Sky phase="day" />
      <div className={cn(styles.wrap, styles.closeText)}>
        <div className={styles.three}>
          <Face number={amara.number} className={undefined} />
          <Face number={mateo.number} className={undefined} />
          <Face number={lina.number} className={undefined} />
        </div>
        <h2 className={styles.title}>Try it as Amara, Mateo or Lina.</h2>
        <div className={styles.actions}>
          <LandingActions continueHref={continueHref} className="w-full sm:w-auto sm:min-w-44" />
          <p className={styles.note}>{demoNote(hours)}</p>
        </div>
      </div>
    </section>
  );
}

export function Footer() {
  return (
    <footer className={cn(styles.wrap, styles.footer)}>
      <div>
        <Wordmark signature />
        <span>MIT licence</span>
        <span>The demo&rsquo;s people and company are invented.</span>
      </div>
      <GitHubLink />
    </footer>
  );
}
