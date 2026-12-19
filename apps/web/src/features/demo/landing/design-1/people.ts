import { type Persona, personas } from "../facts";

// The three people of the demo by name, so a section can say "Lina" without searching the list.
function personaOf(key: Persona["key"]): Persona {
  const found = personas.find((persona) => persona.key === key);
  if (found === undefined) throw new Error(`The demo has no ${key}.`);
  return found;
}

export const lina = personaOf("contributor");
export const mateo = personaOf("teamLead");
export const amara = personaOf("hrAdmin");
