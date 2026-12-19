"use client";

import { CheckCircleIcon } from "@solar-icons/react/linear/check-circle";
import { type ReactNode, useState } from "react";
import { cn } from "@/lib/utils";
import { tabListClasses, tabTriggerClasses } from "@/components/ui/tabs";
import { Face } from "../face";
import { type Persona, personas } from "../facts";
import { regionStyle, ShotPair } from "./shot";
import { type ShotName, shots } from "./shots";
import base from "./landing-page.module.css";
import styles from "./story.module.css";

type Who = Persona["key"];

// The screens each of the three demo people can be shown on, and the role the demo's own bar
// gives them ("Viewing as Amara Okafor, Contributor").
const views: Record<Who, { role: string; screens: readonly { name: ShotName; label: string }[] }> =
  {
    contributor: {
      role: "Contributor",
      screens: [
        { name: "amara-home", label: "Home" },
        { name: "amara-leave", label: "Leave" },
        { name: "amara-attendance", label: "Attendance" },
      ],
    },
    teamLead: {
      role: "Team lead",
      screens: [
        { name: "mateo-approvals", label: "Approvals" },
        { name: "mateo-team", label: "Team" },
      ],
    },
    hrAdmin: {
      role: "HR Admin",
      screens: [
        { name: "lina-dashboard", label: "Dashboard" },
        { name: "lina-hiring", label: "Hiring" },
        { name: "org-chart", label: "Org chart" },
      ],
    },
  };

// The strip's triggers are 32 px high; the area that answers a finger is 44 px (A11Y-16).
const tapArea = "relative after:absolute after:inset-x-0 after:-inset-y-1.5";

const everyScreen = personas.flatMap(({ key }) => views[key].screens);

/** The product's tab strip, as two groups of buttons that change one window. */
function Choice({
  active,
  onChoose,
  children,
}: {
  active: boolean;
  onChoose: () => void;
  children: ReactNode;
}) {
  return (
    <button
      type="button"
      aria-pressed={active}
      data-state={active ? "active" : "inactive"}
      className={cn(tabTriggerClasses, tapArea)}
      onClick={onChoose}
    >
      {children}
    </button>
  );
}

function Detail({ persona }: { persona: Persona }) {
  return (
    <div className={styles.who}>
      <div>
        <Face number={persona.number} className={styles.portrait} />
        <div>
          <p className={styles.name}>{persona.name}</p>
          <p className={base.small}>{persona.title}</p>
        </div>
      </div>
      <p>{persona.role}</p>
      <ul className={styles.finds} aria-label={`Waiting for ${persona.firstName} in the demo`}>
        {persona.finds.map((line) => (
          <li key={line}>
            <CheckCircleIcon aria-hidden />
            {line}
          </li>
        ))}
      </ul>
    </div>
  );
}

/**
 * The product's real screens in one window, with the choice under it: who you are, then which of
 * that person's pages. Each person keeps the page they were last shown on.
 */
export function PeopleWindow() {
  const [who, setWho] = useState<Who>("contributor");
  const [page, setPage] = useState<Record<Who, ShotName>>({
    contributor: "amara-home",
    teamLead: "mateo-approvals",
    hrAdmin: "lina-dashboard",
  });
  const persona = personas.find(({ key }) => key === who) ?? personas[0];
  const shown = page[who];
  if (persona === undefined) return null;
  return (
    <>
      <div className={styles.frame}>
        {everyScreen.map(({ name }) => (
          <div
            key={name}
            className={styles.pane}
            data-active={name === shown}
            aria-hidden={name !== shown}
            style={regionStyle(shots[name].closeUp)}
          >
            <ShotPair name={name} eager={name === "amara-home"} />
          </div>
        ))}
      </div>
      <div className={styles.controls}>
        <fieldset aria-label="See Tenure as" className={cn(tabListClasses, "min-w-0")}>
          {personas.map(({ key, number, firstName }) => (
            <Choice
              key={key}
              active={key === who}
              onChoose={() => {
                setWho(key);
              }}
            >
              <Face number={number} className={styles.face} />
              {firstName}
              <span className={styles.role}>{views[key].role}</span>
            </Choice>
          ))}
        </fieldset>
        <fieldset
          aria-label={`${persona.firstName}'s pages`}
          className={cn(tabListClasses, "min-w-0")}
        >
          {views[who].screens.map(({ name, label }) => (
            <Choice
              key={name}
              active={name === shown}
              onChoose={() => {
                setPage((pages) => ({ ...pages, [who]: name }));
              }}
            >
              {label}
            </Choice>
          ))}
        </fieldset>
      </div>
      <div className={styles.story}>
        <div>
          <h2 className={base.title}>One company, seen by three people.</h2>
          <p className={cn(base.lead, styles.storyLead)}>
            Everyone has Me. Anyone with a direct report also has My team. Admins also have
            Organization.
          </p>
        </div>
        <Detail key={persona.key} persona={persona} />
      </div>
    </>
  );
}
