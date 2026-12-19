import { Wordmark } from "@/components/shared/wordmark";
import { GitHubLink } from "../../components/github-link";
import type { LandingProps } from "../designs";
import { LandingHeader } from "../landing-header";
import { Closing } from "./closing";
import closing from "./closing.module.css";
import { Craft } from "./craft";
import { Handoff } from "./handoff";
import { ModulesIndex } from "./modules-index";
import { Opening } from "./opening";
import { Organization } from "./organization";
import styles from "./page.module.css";
import { People } from "./people";
import { Reveals } from "./reveals";
import { Rule } from "./rule";
import { SelfHost } from "./self-host";

// Landing design 3, "Handoff": one leave request travels through the demo's three people, under
// the sign-in page's sky. Each stop opens one more part of Tenure.
export function Design3({ hours, continueHref }: LandingProps) {
  return (
    <div className={styles.page}>
      <LandingHeader className={styles.header} />
      <Reveals>
        <Opening hours={hours} continueHref={continueHref} />
        <People />
        <Handoff />
        <Rule />
        <Organization />
        <ModulesIndex />
        <SelfHost />
        <Craft />
        <Closing hours={hours} continueHref={continueHref} />
      </Reveals>
      <footer className={`${styles.wrap} ${closing.footer}`}>
        <Wordmark />
        <p>MIT licence</p>
        <p>The demo&rsquo;s people and company are invented.</p>
        <div className={closing.source}>
          <GitHubLink />
        </div>
      </footer>
    </div>
  );
}
