import Image from "next/image";
import { markPath } from "@/components/shared/wordmark";
import { cn } from "@/lib/utils";
import portrait from "../assets/person-02.webp";
import { DeskItem } from "./desk-item";
import styles from "./desk.module.css";

// The things on the desk: the paper each part of the product replaces, filled in with the demo's
// made-up people. They are a picture, so the page's text carries the meaning.

function LeaveSlip() {
  const rows = [
    ["Name", "Hannah Vogel"],
    ["Type", "Annual leave"],
    ["From", "Mon 22 Dec"],
    ["To", "Fri 26 Dec"],
    ["Days", "4, one is a holiday"],
  ] as const;
  return (
    <DeskItem className={cn(styles.item, styles.slip)}>
      <p className={styles.formTitle}>Leave request</p>
      <dl className={styles.fields}>
        {rows.map(([label, value]) => (
          <div key={label} className={styles.field}>
            <dt>{label}</dt>
            <dd>{value}</dd>
          </div>
        ))}
      </dl>
      <p className={styles.stamp}>
        Approved
        <span>Amara Okafor, 18 Dec</span>
      </p>
    </DeskItem>
  );
}

function Payslip() {
  const lines = [
    ["Basic salary", "4,200.00"],
    ["Housing", "900.00"],
    ["Transport", "250.00"],
    ["Loan instalment", "-300.00"],
  ] as const;
  return (
    <DeskItem className={cn(styles.item, styles.payslip)}>
      <p className={styles.formTitle}>Payslip preview</p>
      <p className={styles.formMeta}>November, Hannah Vogel</p>
      <dl className={styles.lines}>
        {lines.map(([label, amount]) => (
          <div key={label} className={styles.line}>
            <dt>{label}</dt>
            <dd>{amount}</dd>
          </div>
        ))}
        <div className={cn(styles.line, styles.total)}>
          <dt>Net</dt>
          <dd>5,050.00</dd>
        </div>
      </dl>
    </DeskItem>
  );
}

function Badge() {
  return (
    <DeskItem className={cn(styles.item, styles.badge)}>
      <span className={styles.slot} />
      <Image src={portrait} alt="" className={styles.photo} sizes="160px" draggable={false} />
      <p className={styles.badgeName}>Amara Okafor</p>
      <p className={styles.badgeTitle}>Head of People</p>
      <svg viewBox="0 0 32 32" className={styles.badgeMark}>
        <path d={markPath} fill="currentColor" />
      </svg>
    </DeskItem>
  );
}

function TimeCard() {
  const days = [
    ["Mon", "08:52", "17:04"],
    ["Tue", "09:01", "17:30"],
    ["Wed", "08:47", "16:58"],
    ["Thu", "09:10", "17:12"],
    ["Fri", "08:55", ""],
  ] as const;
  return (
    <DeskItem className={cn(styles.item, styles.card)}>
      <p className={styles.cardTitle}>Time card</p>
      <table className={styles.punches}>
        <thead>
          <tr>
            <th>Day</th>
            <th>In</th>
            <th>Out</th>
          </tr>
        </thead>
        <tbody>
          {days.map(([day, start, end]) => (
            <tr key={day}>
              <th>{day}</th>
              <td>{start}</td>
              <td>{end}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </DeskItem>
  );
}

function Sticky() {
  return (
    <DeskItem className={cn(styles.item, styles.sticky)}>
      <p>Hannah, thanks for covering Friday. You saved the release.</p>
      <p className={styles.signed}>Yusuf</p>
    </DeskItem>
  );
}

function HireCard() {
  return (
    <DeskItem className={cn(styles.item, styles.role)}>
      <p className={styles.roleTitle}>New hire</p>
      <p>Offer accepted</p>
      <p>Contract signed</p>
      <p>Laptop on order</p>
    </DeskItem>
  );
}

export function DeskObjects() {
  return (
    <div className={styles.mat} aria-hidden>
      <HireCard />
      <Payslip />
      <TimeCard />
      <LeaveSlip />
      <Sticky />
      <Badge />
    </div>
  );
}
