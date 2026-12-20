"use client";

import { RoundTransferHorizontalIcon } from "@solar-icons/react/linear/round-transfer-horizontal";
import { ClockCircleIcon } from "@solar-icons/react/linear/clock-circle";
import { TrashBinTrashIcon } from "@solar-icons/react/linear/trash-bin-trash";
import { useState } from "react";
import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { EmptyState } from "@/components/shared/empty-state";
import { ErrorState } from "@/components/shared/error-state";
import { DateText } from "@/components/shared/format";
import { notify } from "@/components/shared/notify";
import { PersonPicker, type PersonOption } from "@/components/shared/person-picker";
import { TagDot } from "@/components/shared/tag-dot";
import { Button } from "@/components/ui/button";
import { IconButton } from "@/components/ui/icon-button";
import { Label } from "@/components/ui/label";
import { Skeleton } from "@/components/ui/skeleton";
import { Card } from "@/components/ui/card";
import {
  useDeleteShiftAssignment,
  useListShiftAssignments,
} from "@/lib/api/generated/attendance/attendance";
import type { ShiftPeriodResponse } from "@/lib/api/generated/model";
import { problemMessage } from "@/lib/api/problem";
import { useInvalidateShifts } from "../hooks/use-invalidate-shifts";
import { useEmployeeSearch } from "@/lib/api/use-employee-search";
import { ChangeShiftDialog } from "./change-shift-dialog";

function Periods({ employeeId }: { employeeId: string }) {
  const periods = useListShiftAssignments({ employeeId });
  const invalidate = useInvalidateShifts();
  const remove = useDeleteShiftAssignment({ mutation: { onSuccess: invalidate } });
  const [deleting, setDeleting] = useState<ShiftPeriodResponse | null>(null);

  if (periods.isPending) {
    return <Skeleton className="h-24 w-full" />;
  }
  if (periods.isError) {
    return <ErrorState error={periods.error} onRetry={() => void periods.refetch()} />;
  }
  if (periods.data.length === 0) {
    return <EmptyState icon={ClockCircleIcon} title="This person has no shift yet." />;
  }
  return (
    <>
      <Card flush>
        <ol className="divide-y" aria-label="Shift changes">
          {periods.data.map((p) => (
            <li key={p.id} className="flex items-center justify-between gap-4 px-4 py-3">
              <span className="flex min-w-0 flex-col gap-1">
                <span className="flex items-center gap-2 font-medium">
                  <TagDot color={p.color} />
                  {p.shiftName}
                  {p.isCurrent ? (
                    <span className="text-sm font-normal text-muted-foreground">Current</span>
                  ) : null}
                </span>
                <span className="text-sm text-muted-foreground">
                  From <DateText value={p.startsOn} />
                  {p.endsOn === null ? null : (
                    <>
                      {" "}
                      to <DateText value={p.endsOn} />
                    </>
                  )}
                  {p.note === "" ? null : `. ${p.note}`}
                </span>
              </span>
              {/* The earliest change cannot be deleted; its shift is replaced instead (SHF-25). */}
              {p.isEarliest ? null : (
                <IconButton
                  label={`Delete the change from ${p.startsOn}`}
                  onClick={() => setDeleting(p)}
                >
                  <TrashBinTrashIcon aria-hidden />
                </IconButton>
              )}
            </li>
          ))}
        </ol>
      </Card>
      {deleting !== null && (
        <ConfirmDialog
          open
          onOpenChange={(open) => (open ? undefined : setDeleting(null))}
          title={`Delete the change to ${deleting.shiftName}?`}
          description="The shift before it continues in its place."
          confirmLabel="Delete change"
          destructive
          pending={remove.isPending}
          error={remove.error === null ? undefined : problemMessage(remove.error, "shift change")}
          onConfirm={async () => {
            await remove.mutateAsync({ id: deleting.id });
            notify.success("Shift change deleted.");
          }}
        />
      )}
    </>
  );
}

// A person's shift changes over time (SHF-20 to SHF-25): pick a person to see and change them.
export function ShiftHistory({ today }: { today: string }) {
  const search = useEmployeeSearch();
  const [person, setPerson] = useState<PersonOption | null>(null);
  const [changing, setChanging] = useState(false);

  return (
    <section aria-labelledby="history-heading" className="flex flex-col gap-4">
      <div className="flex flex-col gap-1">
        <h2 id="history-heading" className="text-lg font-semibold">
          Shift changes
        </h2>
        <p className="text-sm text-muted-foreground">
          Choose a person to see which shift they work and from when.
        </p>
      </div>
      <div className="flex flex-col gap-2 sm:flex-row sm:items-end">
        <div className="flex flex-col gap-2 sm:w-80">
          <Label htmlFor="history-person">Person</Label>
          <PersonPicker
            id="history-person"
            people={search.people}
            onSearch={search.onSearch}
            loading={search.loading}
            value={person}
            onChange={setPerson}
          />
        </div>
        <Button variant="outline" onClick={() => setChanging(true)}>
          <RoundTransferHorizontalIcon aria-hidden />
          Change shift
        </Button>
      </div>
      {person === null ? null : <Periods employeeId={person.id} />}
      {changing && (
        <ChangeShiftDialog
          today={today}
          person={person ?? undefined}
          onClose={() => setChanging(false)}
        />
      )}
    </section>
  );
}
