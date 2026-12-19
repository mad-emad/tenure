"use client";

import { CheckIcon } from "@solar-icons/react/linear/check";
import { useState } from "react";
import { cn } from "@/lib/utils";
import { Face } from "../face";
import { type AreaName, areas, type Persona, personas } from "../facts";
import styles from "./people.module.css";
import { Shot } from "./shot";
import { type Region, type Screen, screens, whole } from "./shots";

// What each of the demo's three people opens first. A phone shows the start of the page instead
// of the whole window, so its words stay readable.
const close: Region = { x: 376, y: 132, width: 620 };
const views: Record<Persona["key"], { screen: Screen; alt: string }> = {
  contributor: {
    screen: screens.linaHome,
    alt: "Lina's home: today's check-in, her two waiting requests, announcements and leave balances.",
  },
  teamLead: {
    screen: screens.mateoTeam,
    alt: "Mateo's team page: his four direct reports today and three requests waiting for him.",
  },
  hrAdmin: {
    screen: screens.amaraDashboard,
    alt: "Amara's dashboard: 55 current employees, 16 waiting decisions and sign-in activity.",
  },
};

// Who an area is kept for, said to a person who does not have it (01-product.md PROD-09).
const keptFor: Record<AreaName, string> = {
  Me: "For everyone.",
  "My team": "Appears for anyone with a direct report.",
  Organization: "Only for Admins.",
};

function Choice({
  person,
  chosen,
  onChoose,
}: {
  person: Persona;
  chosen: boolean;
  onChoose: (key: Persona["key"]) => void;
}) {
  return (
    <button
      type="button"
      aria-pressed={chosen}
      className={styles.choice}
      onClick={() => {
        onChoose(person.key);
      }}
    >
      <Face number={person.number} className={styles.face} />
      <span className={styles.who}>
        <span className={styles.name}>{person.name}</span>
        <span className={styles.job}>{person.title}</span>
      </span>
      <CheckIcon aria-hidden className={styles.check} />
    </button>
  );
}

function About({ person, hidden }: { person: Persona; hidden: boolean }) {
  return (
    <div className={styles.about} hidden={hidden}>
      <p className={styles.role}>{person.role}</p>
      <div>
        <h3 className={styles.label}>{person.firstName} sees</h3>
        <dl className={styles.areas}>
          {areas.map(({ name, holds }) => {
            const open = person.areas.includes(name);
            return (
              <div key={name} className={open ? undefined : styles.closed}>
                <dt>{name}</dt>
                <dd>{open ? holds : keptFor[name]}</dd>
              </div>
            );
          })}
        </dl>
      </div>
      <div>
        <h3 className={styles.label}>Waiting in the demo</h3>
        <ul className={styles.finds}>
          {person.finds.map((find) => (
            <li key={find}>{find}</li>
          ))}
        </ul>
      </div>
    </div>
  );
}

/**
 * The demo's three people as one working control: choose who to be and the window shows that
 * person's own screen, with the areas they see and what the demo has waiting for them.
 */
export function PeopleStage() {
  const [chosen, setChosen] = useState<Persona["key"]>("contributor");
  return (
    <>
      <div className={styles.stage}>
        <div className={styles.frame}>
          {personas.map(({ key }) => (
            <Shot
              key={key}
              screen={views[key].screen}
              alt={views[key].alt}
              region={whole}
              narrow={close}
              className={cn(styles.view, key === chosen && styles.viewOn)}
            />
          ))}
        </div>
      </div>
      <fieldset className={styles.picker}>
        <legend className="sr-only">Enter the demo as</legend>
        {personas.map((person) => (
          <Choice
            key={person.key}
            person={person}
            chosen={person.key === chosen}
            onChoose={setChosen}
          />
        ))}
      </fieldset>
      <div aria-live="polite">
        {personas.map((person) => (
          <About key={person.key} person={person} hidden={person.key !== chosen} />
        ))}
      </div>
    </>
  );
}
