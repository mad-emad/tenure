import { BuildingsIcon } from "@solar-icons/react/linear/buildings";
import { CaseIcon } from "@solar-icons/react/linear/case";
import { ClockCircleIcon } from "@solar-icons/react/linear/clock-circle";
import { FolderIcon } from "@solar-icons/react/linear/folder";
import { UsersGroupRoundedIcon } from "@solar-icons/react/linear/users-group-rounded";
import { WalletIcon } from "@solar-icons/react/linear/wallet";
import type { ComponentType, SVGProps } from "react";
import { cn } from "@/lib/utils";
import { Face } from "../face";
import { type ModuleGroup, modules, story } from "../facts";
import { roster } from "../roster";
import { Crop } from "./shot";
import base from "./design-1.module.css";
import styles from "./showcase.module.css";

/** The Organization area: the dashboard an Admin opens on, and the tree the managers come from. */
export function Organization() {
  return (
    <section className={cn(base.section, base.wrap)}>
      <div className={base.head}>
        <h2 className={base.title}>Admins run the whole organization.</h2>
        <p className={base.lead}>
          People, structure, policies, shifts, compensation, hiring, exits and the audit trail, in
          one area.
        </p>
      </div>
      <div className={styles.org}>
        <figure>
          <Crop name="org-chart" region={[940, 396, 560, 504]} />
          <figcaption className={styles.caption}>
            The org chart. A manager is derived from the reporting line, never assigned.
          </figcaption>
        </figure>
        <figure>
          <div className={styles.pan}>
            <Crop name="amara-dashboard" region={[368, 140, 1536, 976]} />
          </div>
          <figcaption className={styles.caption}>
            Amara&rsquo;s dashboard: head count, the decisions waiting by kind, and who is joining
            or leaving.
          </figcaption>
        </figure>
      </div>
    </section>
  );
}

type Icon = ComponentType<SVGProps<SVGSVGElement>>;

const groups: readonly { name: ModuleGroup; icon: Icon }[] = [
  { name: "People", icon: UsersGroupRoundedIcon },
  { name: "Time", icon: ClockCircleIcon },
  { name: "Pay and money", icon: WalletIcon },
  { name: "Records", icon: FolderIcon },
  { name: "Hiring and exits", icon: CaseIcon },
  { name: "Company", icon: BuildingsIcon },
];

/** Everything the product holds, by group: a name and one line each, no cards. */
export function Modules() {
  return (
    <section className={cn(base.section, base.wrap)}>
      <div className={base.head}>
        <h2 className={base.title}>Twenty modules, one sign-in.</h2>
        <p className={base.lead}>
          From the directory to the audit trail, each person sees the part their role allows.
        </p>
      </div>
      <div className={styles.groups}>
        {groups.map(({ name, icon: GroupIcon }) => (
          <div key={name} className={styles.group}>
            <h3>
              <GroupIcon aria-hidden />
              {name}
            </h3>
            <dl>
              {modules
                .filter(({ group }) => group === name)
                .map((module) => (
                  <div key={module.name}>
                    <dt>{module.name}</dt>
                    <dd>{module.line}</dd>
                  </div>
                ))}
            </dl>
          </div>
        ))}
      </div>
    </section>
  );
}

const figures: readonly { count: number; of: string }[] = [
  { count: story.companies, of: "companies" },
  { count: story.people, of: "people" },
  { count: story.shifts, of: "shifts" },
  { count: story.attendanceDays, of: "attendance days" },
  { count: story.leaveRequests, of: "leave requests" },
  { count: story.assets, of: "assets" },
  { count: story.hiringCases, of: "hiring cases" },
  { count: story.announcements, of: "announcements" },
];

/** The demo's company: all 56 invented people, and what one click creates for a visitor. */
export function Company({ hours }: { hours: number }) {
  return (
    <section className={base.section}>
      <div className={cn(base.wrap, base.head)}>
        <h2 className={base.title}>The demo is a whole company.</h2>
        <p className={base.lead}>
          {story.organization} has {story.people} invented people. One click gives you a private
          copy of it, deleted after {hours} hours.
        </p>
      </div>
      <ul className={styles.mosaic} aria-label={`The ${String(story.people)} people of the demo`}>
        {roster.map(({ number, name, title }) => (
          <li key={number} className={styles.tile}>
            <Face number={number} className={undefined} />
            <span className="sr-only">
              {name}, {title}
            </span>
          </li>
        ))}
      </ul>
      <dl className={cn(base.wrap, styles.figures)}>
        {figures.map(({ count, of }) => (
          <div key={of}>
            <dt>{count}</dt>
            <dd>{of}</dd>
          </div>
        ))}
      </dl>
    </section>
  );
}
