import { Face } from "../face";
import { areasOf, type Stop, stops } from "./journey-data";
import { JourneyPin } from "./journey-pin";
import styles from "./journey.module.css";
import page from "./page.module.css";
import { View } from "./shot";

function Scene({ stop }: { stop: Stop }) {
  return (
    <figure className={styles.figure}>
      <View
        name={stop.screen}
        alt={stop.alt}
        focus={stop.focus}
        narrow={stop.narrow}
        mark={stop.mark}
      />
      <figcaption className={styles.caption}>{stop.line}</figcaption>
    </figure>
  );
}

// The same three stops as a list, for a phone and for a window too short to hold the stage.
function Stack() {
  return (
    <ol className={styles.stack}>
      {stops.map((stop) => (
        <li key={stop.person.key} className={styles.stop}>
          <div className={styles.header}>
            <Face number={stop.person.number} className={styles.face} />
            <span className={styles.who}>
              <span className={styles.name}>{stop.person.name}</span>
              <span className={styles.role}>{stop.person.title}</span>
              <span className={styles.role}>{areasOf(stop.person)}</span>
            </span>
          </div>
          <Scene stop={stop} />
        </li>
      ))}
    </ol>
  );
}

/** One leave request, followed from the person who asks to the two who see it next. */
export function Journey() {
  return (
    <section className={styles.journey} aria-labelledby="handover-journey">
      <JourneyPin
        intro={
          <>
            <h2 id="handover-journey" className={page.h2}>
              Follow one leave request
            </h2>
            <p className={page.lead}>
              Lina asks for two days off. Three people see it, each from their own side.
            </p>
          </>
        }
        seats={stops.map(({ person }) => ({
          key: person.key,
          number: person.number,
          name: person.name,
          title: person.title,
          areas: areasOf(person),
        }))}
        scenes={stops.map((stop) => (
          <Scene key={stop.person.key} stop={stop} />
        ))}
        stack={<Stack />}
      />
    </section>
  );
}
