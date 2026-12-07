import { useDeferredValue, useState } from "react";
import type { PersonOption } from "@/components/shared/person-picker";
import { useListEmployees } from "@/lib/api/generated/people/people";

/** Everyone, Ended people included, for the Admin loans list's employee filter (LOAN-21, LOAN-23). */
export function useEmployeeSearch() {
  const [search, setSearch] = useState("");
  const q = useDeferredValue(search);
  const list = useListEmployees({ q: q === "" ? undefined : q, pageSize: 25 });
  const people: PersonOption[] = (list.data?.items ?? []).map((item) => ({
    id: item.id,
    displayName: item.name,
    pictureUrl: item.pictureUrl,
    secondary: item.employeeNumber,
  }));
  return { people, onSearch: setSearch, loading: list.isFetching };
}
