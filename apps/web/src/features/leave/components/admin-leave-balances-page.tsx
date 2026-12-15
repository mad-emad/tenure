"use client";

import { UserSearchIcon } from "@solar-icons/react/linear/user-search";
import { useId, useState } from "react";
import { EmptyState } from "@/components/shared/empty-state";
import { ErrorState } from "@/components/shared/error-state";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { PersonPicker, type PersonOption } from "@/components/shared/person-picker";
import { RouteTabs } from "@/components/shared/route-tabs";
import { CardSkeleton } from "@/components/shared/skeletons";
import { useGetLeaveBalances } from "@/lib/api/generated/leave/leave";
import type { LeavePolicyBalance } from "@/lib/api/generated/model";
import { useListEmployees } from "@/lib/api/generated/people/people";
import { routes } from "@/lib/routes";
import { AdjustBalanceDialog } from "./adjust-balance-dialog";
import { LeaveBalances } from "./leave-balances";

function SelectedBalances({ person }: { person: PersonOption }) {
  const record = useGetLeaveBalances(person.id);
  const [editing, setEditing] = useState<LeavePolicyBalance | null>(null);
  if (record.isPending) return <CardSkeleton />;
  if (record.isError)
    return <ErrorState error={record.error} onRetry={() => void record.refetch()} />;
  const data = record.data;
  return (
    <section aria-labelledby="leave-balance-person" className="flex flex-col gap-3">
      <h2 id="leave-balance-person" className="text-lg font-semibold">
        {person.displayName}
      </h2>
      <LeaveBalances policies={data.policies} onAdjust={data.canAdjust ? setEditing : undefined} />
      {editing && (
        <AdjustBalanceDialog
          id={person.id}
          row={editing}
          today={data.today}
          onClose={() => setEditing(null)}
        />
      )}
    </section>
  );
}

export function AdminLeaveBalancesPage() {
  const labelId = useId();
  const [q, setQ] = useState("");
  const [person, setPerson] = useState<PersonOption | null>(null);
  const employees = useListEmployees({ q, pageSize: 20 });
  const options = (employees.data?.items ?? []).map((item) => ({
    id: item.id,
    displayName: item.name,
    pictureUrl: item.pictureUrl,
  }));
  return (
    <Page>
      <PageHeader title="Leave balances" tabs={<RouteTabs of={routes.admin.leave} />} />
      {employees.isError ? (
        <ErrorState error={employees.error} onRetry={() => void employees.refetch()} />
      ) : (
        <div className="grid gap-2 text-sm">
          <span id={labelId}>Person</span>
          <PersonPicker
            aria-labelledby={labelId}
            value={person}
            onChange={setPerson}
            onSearch={setQ}
            people={options}
            loading={employees.isPending}
          />
        </div>
      )}
      {person ? (
        <SelectedBalances key={person.id} person={person} />
      ) : (
        <EmptyState icon={UserSearchIcon} title="Choose a person to see their leave balances." />
      )}
    </Page>
  );
}
