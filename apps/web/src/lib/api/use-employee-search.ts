import { useDeferredValue, useState } from "react";
import { useGetEmployee, useListEmployees } from "@/lib/api/generated/people/people";

/**
 * Admin search includes people whose employment has ended. Given the id a filter already holds
 * (from the URL after a reload, a link or Back), it also returns that person, loading them when
 * they are not among the first results, so the picker never shows "Anyone" while the list is
 * filtered.
 */
export function useEmployeeSearch(selectedId?: string | null) {
  const [search, setSearch] = useState("");
  const q = useDeferredValue(search);
  const list = useListEmployees({ q: q === "" ? undefined : q, pageSize: 25 });
  const people = (list.data?.items ?? []).map((item) => ({
    id: item.id,
    displayName: item.name,
    pictureUrl: item.pictureUrl,
    secondary: item.employeeNumber,
  }));
  const listed = people.find((person) => person.id === selectedId) ?? null;
  const missing = Boolean(selectedId) && listed === null && !list.isPending;
  const one = useGetEmployee(selectedId ?? "", { query: { enabled: missing } });
  const card = missing ? one.data?.card : undefined;
  const selected =
    listed ??
    (card === undefined
      ? null
      : {
          id: card.id,
          displayName: card.name,
          pictureUrl: card.pictureUrl,
          secondary: card.jobTitle,
        });
  return { people, onSearch: setSearch, loading: list.isFetching, selected };
}

export type EmployeeSearch = ReturnType<typeof useEmployeeSearch>;
