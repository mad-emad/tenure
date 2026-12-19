import { BuildingsIcon } from "@solar-icons/react/linear/buildings";
import { CaseIcon } from "@solar-icons/react/linear/case";
import { ClockCircleIcon } from "@solar-icons/react/linear/clock-circle";
import { FolderIcon } from "@solar-icons/react/linear/folder";
import { UsersGroupRoundedIcon } from "@solar-icons/react/linear/users-group-rounded";
import { WalletIcon } from "@solar-icons/react/linear/wallet";
import type { CSSProperties } from "react";
import { cn } from "@/lib/utils";
import { Face } from "../face";
import { type ModuleGroup, modules, story } from "../facts";
import { roster } from "../roster";
import type { Icon } from "./icon";
import { Pan, SeenStage } from "./scroll-stage";
import { Crop } from "./shot";
import type { Region } from "./shots";
import base from "./landing-page.module.css";
import styles from "./showcase.module.css";

// The parts of the two screens this section looks at. The chart is cut inside its own canvas, above
// the third row of people; the dashboard is cut in the white under its second row of cards.
const chartTop: Region = [933, 386, 544, 518];
const chartRow: Region = [395, 386, 1471, 518];
const dashboard: Region = [383, 250, 1495, 883];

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
          {/* The top of the tree beside the dashboard and on a phone; a full row of it between. */}
          <Crop name="org-chart" region={chartTop} className={styles.alone} />
          <Crop name="org-chart" region={chartRow} className={styles.inRow} />
          <figcaption className={styles.caption}>
            The org chart. A manager is derived from the reporting line, never assigned.
          </figcaption>
        </figure>
        <figure>
          <Pan className={styles.pan} label="Lina's dashboard">
            <Crop name="lina-dashboard" region={dashboard}>
              <span className={styles.stop} />
              <span className={styles.stop} />
              <span className={styles.stop} />
            </Crop>
          </Pan>
          <figcaption className={styles.caption}>
            Lina&rsquo;s dashboard: head count, the decisions waiting by kind, and who is joining or
            leaving.
          </figcaption>
        </figure>
      </div>
    </section>
  );
}

const groups: readonly { name: ModuleGroup; icon: Icon }[] = [
  { name: "People", icon: UsersGroupRoundedIcon },
  { name: "Time", icon: ClockCircleIcon },
  { name: "Pay and money", icon: WalletIcon },
  { name: "Records", icon: FolderIcon },
  { name: "Hiring and exits", icon: CaseIcon },
  { name: "Company", icon: BuildingsIcon },
];

/**
 * Everything the product holds, by group: a name and two lines each, in ruled cells. Each group
 * carries the icon the product's own menu gives it.
 */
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
            <span className={styles.badge}>
              <GroupIcon aria-hidden />
            </span>
            <h3>{name}</h3>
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

/** A tile's place in the wall, for the CSS that brings the people in one after another. */
function order(index: number): CSSProperties {
  const style: CSSProperties = {};
  // Custom properties are not in React's style type, so they are added to a typed object.
  Object.assign(style, { "--i": index });
  return style;
}

/** The demo's company: all 40 invented people, and what one click creates for a visitor. */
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
      <SeenStage className={styles.wall}>
        <Pan className={styles.strip} label="The demo's people">
          <ul
            className={styles.mosaic}
            aria-label={`The ${String(story.people)} people of the demo`}
          >
            {roster.map(({ number, name, title }, index) => (
              <li key={number} className={styles.tile} style={order(index)}>
                <Face number={number} className={undefined} />
                <span className="sr-only">
                  {name}, {title}
                </span>
              </li>
            ))}
          </ul>
        </Pan>
      </SeenStage>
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
