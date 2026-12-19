"use client";

import { type ReactNode, useState } from "react";
import { cn } from "@/lib/utils";
import { Face } from "../face";
import styles from "./company.module.css";

export type Team = { name: string; people: readonly string[] };

type Member = { number: number; name: string; department: string };

/**
 * The demo company as its portraits, with its departments as a list of buttons: choosing one
 * keeps its people lit and names them. The portraits are pictures only; the names are the text.
 */
export function CompanyWall({
  people,
  teams,
  organization,
  intro,
}: {
  people: readonly Member[];
  teams: readonly Team[];
  organization: string;
  intro: ReactNode;
}) {
  const [chosen, setChosen] = useState<string | null>(null);
  const team = teams.find(({ name }) => name === chosen);
  return (
    <div className={styles.company}>
      <div className={styles.words}>
        {intro}
        <ul className={styles.teams} aria-label="Departments">
          <li>
            <button
              type="button"
              className={styles.team}
              aria-pressed={chosen === null}
              onClick={() => {
                setChosen(null);
              }}
            >
              <span>Everyone</span>
              <span className={styles.count}>{people.length}</span>
            </button>
          </li>
          {teams.map(({ name, people: members }) => (
            <li key={name}>
              <button
                type="button"
                className={styles.team}
                aria-pressed={chosen === name}
                onClick={() => {
                  setChosen(name);
                }}
              >
                <span>{name}</span>
                <span className={styles.count}>{members.length}</span>
              </button>
            </li>
          ))}
        </ul>
      </div>
      <div className={styles.picture}>
        <div className={styles.wall} aria-hidden>
          {people.map(({ number, department }) => (
            <Face
              key={number}
              number={number}
              className={cn(
                styles.face,
                chosen !== null && department !== chosen && styles.faceOff,
              )}
            />
          ))}
        </div>
        <p className={styles.names} aria-live="polite">
          {team === undefined
            ? `All ${String(people.length)} people of ${organization}.`
            : `${team.name}: ${team.people.join(", ")}.`}
        </p>
      </div>
    </div>
  );
}
