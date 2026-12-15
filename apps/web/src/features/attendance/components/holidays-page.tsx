"use client";

import { AddCircleIcon } from "@solar-icons/react/linear/add-circle";
import { CalendarMarkIcon } from "@solar-icons/react/linear/calendar-mark";
import { useState } from "react";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import { useTableState } from "@/components/shared/data-table/use-table-state";
import { DateText } from "@/components/shared/format";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { Button } from "@/components/ui/button";
import { useListHolidaySets } from "@/lib/api/generated/attendance/attendance";
import type { ListHolidaySetsItem } from "@/lib/api/generated/model";
import { DeleteHolidaySetDialog } from "./delete-holiday-set-dialog";
import { HolidaySetFormSheet } from "./holiday-set-form-sheet";

const columns: DataTableColumn<ListHolidaySetsItem>[] = [
  { id: "name", header: "Name", sortKey: "name", cell: (s) => s.name },
  {
    id: "multiplier",
    header: "Pay multiplier",
    sortKey: "payMultiplier",
    align: "end",
    cell: (s) => <span className="tabular-nums">× {s.payMultiplier.toFixed(2)}</span>,
  },
  { id: "holidays", header: "Holidays", align: "end", cell: (s) => s.holidayCount },
  {
    id: "next",
    header: "Next holiday",
    hideable: true,
    cell: (s) =>
      s.nextHoliday === null || s.nextHoliday === undefined ? (
        "–"
      ) : (
        <DateText value={s.nextHoliday} />
      ),
  },
  { id: "shifts", header: "Shifts", align: "end", hideable: true, cell: (s) => s.shiftCount },
];

// Holiday sets (02-rules/shifts-and-holidays.md SHF-30 to SHF-36), in the Admin area.
export function HolidaysPage() {
  const table = useTableState({ defaultSort: "name" });
  const sets = useListHolidaySets(table.params);
  // `id: null` adds a set; an id edits that one.
  const [editing, setEditing] = useState<{ id: string | null } | null>(null);
  const [deleting, setDeleting] = useState<ListHolidaySetsItem | null>(null);
  const addButton = (
    <Button onClick={() => setEditing({ id: null })}>
      <AddCircleIcon aria-hidden />
      Add holiday set
    </Button>
  );

  return (
    <Page>
      <PageHeader title="Holidays" actions={addButton} />
      <DataTable
        columns={columns}
        query={sets}
        table={table}
        searchLabel="Search holiday sets"
        emptyState={{ icon: CalendarMarkIcon, title: "No holiday sets yet", action: addButton }}
        rowActions={(s) => [
          { label: "Edit", onSelect: () => setEditing({ id: s.id }) },
          { label: "Delete", onSelect: () => setDeleting(s), destructive: true },
        ]}
      />
      {editing !== null && <HolidaySetFormSheet id={editing.id} onClose={() => setEditing(null)} />}
      {deleting !== null && (
        <DeleteHolidaySetDialog set={deleting} onClose={() => setDeleting(null)} />
      )}
    </Page>
  );
}
