import { useDeferredValue, useState } from "react";
import type { PersonOption } from "@/components/shared/person-picker";
import { useListAttendanceDays } from "@/lib/api/generated/attendance/attendance";

/**
 * People employed in a range, for the Admin's pickers. It reads the attendance list, which every
 * Admin may read, until People offers a person search (requested from the integrator).
 */
export function usePeopleSearch(range: { from: string; to: string }) {
  const [search, setSearch] = useState("");
  const q = useDeferredValue(search);
  const list = useListAttendanceDays({ ...range, q: q === "" ? undefined : q, pageSize: 25 });
  const people: PersonOption[] = (list.data?.items ?? []).map((item) => ({
    id: item.employeeId,
    displayName: item.name,
    pictureUrl: null,
    secondary: item.employeeNumber,
  }));
  return { people, onSearch: setSearch, loading: list.isFetching };
}
