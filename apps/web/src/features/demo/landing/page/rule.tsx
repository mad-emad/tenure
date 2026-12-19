import { BillListIcon } from "@solar-icons/react/linear/bill-list";
import { CalendarIcon } from "@solar-icons/react/linear/calendar";
import { ClockCircleIcon } from "@solar-icons/react/linear/clock-circle";
import { DocumentTextIcon } from "@solar-icons/react/linear/document-text";
import { HandMoneyIcon } from "@solar-icons/react/linear/hand-money";
import { Logout2Icon } from "@solar-icons/react/linear/logout-2";
import { WalletMoneyIcon } from "@solar-icons/react/linear/wallet-money";
import type { CSSProperties } from "react";
import { cn } from "@/lib/utils";
import { Face } from "../face";
import { approvals } from "../facts";
import type { Icon } from "./icon";
import { lina, mateo } from "./people";
import base from "./landing-page.module.css";
import styles from "./story.module.css";

// Each kind of request with the icon the product's own menu gives it.
const icons: Record<string, Icon> = {
  "Leave request": CalendarIcon,
  "Attendance correction": ClockCircleIcon,
  "Expense request": BillListIcon,
  "Marking an expense paid": WalletMoneyIcon,
  "Loan request": HandMoneyIcon,
  "Resignation or termination": Logout2Icon,
  "Document verification": DocumentTextIcon,
};

const byManager = approvals.filter(({ decidedBy }) => decidedBy.startsWith("Manager"));
const byAdmin = approvals.filter(({ decidedBy }) => !decidedBy.startsWith("Manager"));

const statement = ["Nobody", "decides", "their", "own", "request."];

/** A word's place in the statement, for the CSS that lights the words one after another. */
function place(index: number): CSSProperties {
  const style: CSSProperties = {};
  // Custom properties are not in React's style type, so they are added to a typed object.
  Object.assign(style, { "--i": index });
  return style;
}

function Deciders({ heading, requests }: { heading: string; requests: typeof approvals }) {
  return (
    <div className={styles.cell}>
      <h3>{heading}</h3>
      <ul>
        {requests.map(({ request }) => {
          const RequestIcon = icons[request];
          return (
            <li key={request}>
              {RequestIcon === undefined ? null : <RequestIcon aria-hidden />}
              {request}
            </li>
          );
        })}
      </ul>
    </div>
  );
}

/**
 * The rule the product is built round, said once at the page's largest size, with the two people
 * in the demo it stops and the list of who decides what.
 */
export function Rule() {
  return (
    <section className={cn(styles.rule, "dark")}>
      <div className={base.wrap}>
        <h2 className={styles.statement}>
          {statement.map((word, index) => (
            <span key={word} style={place(index)}>
              {word}{" "}
            </span>
          ))}
        </h2>
        <div className={styles.ruleBody}>
          <ul className={cn(styles.cell, styles.cases)}>
            <li>
              <Face number={mateo.number} className={styles.avatar} />
              <span>Mateo approves his team&rsquo;s requests. His own wait for someone else.</span>
            </li>
            <li>
              <Face number={lina.number} className={styles.avatar} />
              <span>Lina runs the organization, and still cannot approve her own requests.</span>
            </li>
          </ul>
          <Deciders heading="Decided by a manager or an Admin" requests={byManager} />
          <Deciders heading="Decided by an Admin" requests={byAdmin} />
        </div>
      </div>
    </section>
  );
}
