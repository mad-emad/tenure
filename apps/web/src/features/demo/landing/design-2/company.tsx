import { story } from "../facts";
import { roster } from "../roster";
import { CompanyWall, type Team } from "./company-wall";
import page from "./page.module.css";

// The roster's departments in the order they first appear, each with its people.
const teams: readonly Team[] = [...new Set(roster.map(({ department }) => department))].map(
  (name) => ({
    name,
    people: roster
      .filter(({ department }) => department === name)
      .map(({ name: person }) => person),
  }),
);

const people = roster.map(({ number, name, department }) => ({ number, name, department }));

/** What the demo holds: the invented company a visitor walks into, drawn as its 56 people. */
export function Company({ hours }: { hours: number }) {
  return (
    <section className={page.section} aria-labelledby="handover-company">
      <div className={page.inner}>
        <CompanyWall
          people={people}
          teams={teams}
          organization={story.organization}
          intro={
            <>
              <h2 id="handover-company" className={page.h2}>
                The demo is a company of {story.people}
              </h2>
              <p className={page.lead}>
                Each visitor gets their own copy of {story.organization}, with{" "}
                {story.attendanceDays} days of attendance, {story.leaveRequests} leave requests and{" "}
                {story.assets} assets already in it. It is deleted after {hours} hours.
              </p>
            </>
          }
        />
      </div>
    </section>
  );
}
