import { useDeferredValue, useState } from "react";
import { useListEmployees } from "@/lib/api/generated/people/people";

/** Admin search includes people whose employment has ended. */
export function useEmployeeSearch() {
  const [search, setSearch] = useState("");
  const q = useDeferredValue(search);
  const list = useListEmployees({ q: q === "" ? undefined : q, pageSize: 25 });
  const people = (list.data?.items ?? []).map((item) => ({
    id: item.id,
    displayName: item.name,
    pictureUrl: item.pictureUrl,
    secondary: item.employeeNumber,
  }));
  return { people, onSearch: setSearch, loading: list.isFetching };
}
