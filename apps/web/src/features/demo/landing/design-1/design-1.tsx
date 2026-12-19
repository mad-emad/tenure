import { cn } from "@/lib/utils";
import type { LandingProps } from "../landing-props";
import { LandingHeader } from "../landing-header";
import { Close, Craft, Footer, SelfHost } from "./ending";
import { Handoff } from "./handoff";
import { Opening, People } from "./opening";
import { Rule } from "./rule";
import { ScrollStage } from "./scroll-stage";
import { Company, Modules, Organization } from "./sections";
import { Sky } from "./sky";
import styles from "./design-1.module.css";

/**
 * Landing design 1, "Daybreak". The brand's sky opens the page at night with the disc on the
 * ridge and closes it in daylight; between the two, the product's real screens carry one leave
 * request from the person who asks to the person who decides, and then show the rest.
 */
export function Design1({ hours, continueHref }: LandingProps) {
  return (
    <div className={styles.page}>
      <ScrollStage className={styles.backdrop}>
        <Sky phase="dawn" />
      </ScrollStage>
      <LandingHeader className={cn(styles.header, "dark")} />
      <main>
        <Opening hours={hours} continueHref={continueHref} />
        <People />
        <Handoff />
        <Rule />
        <Organization />
        <Modules />
        <Company hours={hours} />
        <SelfHost />
        <Craft />
        <Close hours={hours} continueHref={continueHref} />
      </main>
      <Footer />
    </div>
  );
}
