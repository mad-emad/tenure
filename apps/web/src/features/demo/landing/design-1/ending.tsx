import { ArrowRightUpIcon } from "@solar-icons/react/linear/arrow-right-up";
import { ThemeToggle } from "@/components/shared/theme-toggle";
import { Wordmark } from "@/components/shared/wordmark";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";
import { GitHubLink } from "../../components/github-link";
import { demoNote, type LandingProps } from "../landing-props";
import { Face } from "../face";
import { craft, sourceUrl, stack } from "../facts";
import { LandingActions } from "../landing-actions";
import { CommandBlock, type Step } from "./command-block";
import { amara, lina, mateo } from "./people";
import { Sky } from "./sky";
import styles from "./design-1.module.css";
import show from "./showcase.module.css";

// The README's own four commands, each with what the README says about it.
const steps: readonly Step[] = [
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
      <CommandBlock steps={steps}>
        Open http://localhost:3000, enter the setup code from the log, and create your organization
        and its first Admin.
      </CommandBlock>
    </section>
  );
}

/** How the repository keeps itself honest, and where to read it. */
export function Craft() {
  return (
    <section className={cn(styles.section, styles.wrap)}>
      <h2 className={cn(styles.title, show.craftTitle)}>How the code is kept honest.</h2>
      <dl className={show.craft}>
        {craft.map(({ name, line }) => (
          <div key={name}>
            <dt>{name}</dt>
            <dd>{line}</dd>
          </div>
        ))}
      </dl>
      <div className={show.source}>
        <Button asChild variant="outline">
          <a href={sourceUrl} target="_blank" rel="noreferrer">
            GitHub
            <ArrowRightUpIcon aria-hidden className="rtl:-scale-x-100" />
          </a>
        </Button>
      </div>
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

/** The page's foot: where the code is, what it may be used for, who made it, and the theme. */
export function Footer() {
  return (
    <footer className={cn(styles.wrap, styles.footer)}>
      <div>
        <Wordmark signature />
        <GitHubLink />
      </div>
      <div>
        <p>
          <span>MIT licence</span>
          <span>The demo&rsquo;s people and company are invented.</span>
        </p>
        <div className={styles.made}>
          <span>Designed and developed by Emad</span>
          <ThemeToggle variant="compact" />
        </div>
      </div>
    </footer>
  );
}
