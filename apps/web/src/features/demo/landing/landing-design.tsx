import { Blueprint } from "./blueprint/blueprint";
import { Cover } from "./cover/cover";
import type { LandingDesignId, LandingProps } from "./designs";
import { Desk } from "./desk/desk";
import { RollCall } from "./rollcall/roll-call";
import { Year } from "./year/year";

const designs = { "1": RollCall, "2": Year, "3": Desk, "4": Cover, "5": Blueprint };

/** One of the five landing designs being compared, by its number. */
export function LandingDesign({ design, ...props }: LandingProps & { design: LandingDesignId }) {
  const Design = designs[design];
  return <Design {...props} />;
}
