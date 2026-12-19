import { Wordmark } from "@/components/shared/wordmark";
import { cn } from "@/lib/utils";
import { GitHubLink } from "../../components/github-link";
import type { LandingProps } from "../designs";
import { LandingHeader } from "../landing-header";
import { Built } from "./built";
import { Closing } from "./closing";
import { Company } from "./company";
import { Day } from "./day";
import { Host } from "./host";
import { Journey } from "./journey";
import { Modules } from "./modules";
import { Opening } from "./opening";
import styles from "./page.module.css";
import { Rule } from "./rule";

// Landing design 2, "Handover": one leave request followed from the person who asks to the people
// who decide and oversee, in windows onto the real product, under the sign-in sky.
export function Design2({ hours, continueHref }: LandingProps) {
  return (
    <div className={styles.page}>
      <LandingHeader className={cn("dark", styles.header)} />
      <main>
        <Opening hours={hours} continueHref={continueHref} />
        <Journey />
        <Rule />
        <Day />
        <Modules />
        <Company hours={hours} />
        <Host />
        <Built />
        <Closing hours={hours} continueHref={continueHref} />
      </main>
      <div className={styles.footerWrap}>
        <footer className={styles.footer}>
          <Wordmark signature className={styles.footerMark} />
          <p>The demo&apos;s people and company are invented.</p>
          <div className={styles.footerEnd}>
            <span>MIT licence</span>
            <GitHubLink />
          </div>
        </footer>
      </div>
    </div>
  );
}
