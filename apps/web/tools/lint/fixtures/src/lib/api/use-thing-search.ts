import { getThing } from "@/lib/api/generated/client";

export function useThingSearch() {
  return getThing();
}
