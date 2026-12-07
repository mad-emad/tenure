import { useDeferredValue, useState } from "react";
import type { PersonOption } from "@/components/shared/person-picker";
import { useListDirectory, useListEmployees } from "@/lib/api/generated/people/people";

function useQuery() {
  const [search, setSearch] = useState("");
  const q = useDeferredValue(search);
  return { q: q === "" ? undefined : q, onSearch: setSearch };
}

/**
 * The people whose employment has not ended, for the Admin's pickers that act on current people
 * ("change shift", "mark full day"): People's directory search (PPL-60).
 */
export function useDirectorySearch() {
  const { q, onSearch } = useQuery();
  const list = useListDirectory({ q, pageSize: 25 });
  const people: PersonOption[] = (list.data?.items ?? []).map((item) => ({
    id: item.id,
    displayName: item.name,
    pictureUrl: item.pictureUrl,
    secondary: item.jobTitle,
  }));
  return { people, onSearch, loading: list.isFetching };
}

/**
 * Everyone, Ended people included, for a picker that reads a person's past (their shift history):
 * People's employee list, which only Admins may read (PPL-61).
 */
export function useEmployeeSearch() {
  const { q, onSearch } = useQuery();
  const list = useListEmployees({ q, pageSize: 25 });
  const people: PersonOption[] = (list.data?.items ?? []).map((item) => ({
    id: item.id,
    displayName: item.name,
    pictureUrl: item.pictureUrl,
    secondary: item.employeeNumber,
  }));
  return { people, onSearch, loading: list.isFetching };
}
