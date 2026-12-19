import { type Persona, personas } from "../facts";

// The three people of the demo by name, so a section can say "Amara" without searching the list.
function personaOf(key: Persona["key"]): Persona {
  const found = personas.find((persona) => persona.key === key);
  if (found === undefined) throw new Error(`The demo has no ${key}.`);
  return found;
}

export const amara = personaOf("contributor");
export const mateo = personaOf("teamLead");
export const lina = personaOf("hrAdmin");
