"use client";

import { LetterIcon } from "@solar-icons/react/linear/letter";
import { UploadMinimalisticIcon } from "@solar-icons/react/linear/upload-minimalistic";
import { AddIcon } from "@solar-icons/react/linear/add";
import { UsersGroupTwoRoundedIcon } from "@solar-icons/react/linear/users-group-two-rounded";
import Link from "next/link";
import { useState } from "react";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import { useTableState } from "@/components/shared/data-table/use-table-state";
import { DateText } from "@/components/shared/format";
import { notify } from "@/components/shared/notify";
import { Page } from "@/components/shared/page";
import { ExportMenu } from "@/components/shared/export-menu";
import {
  ActionLabel,
  PageHeader,
  primaryActionClasses,
  quietActionClasses,
} from "@/components/shared/page-header";
import { StatusBadge } from "@/components/shared/status-badge";
import { UserCell } from "@/components/shared/user-cell";
import { Button } from "@/components/ui/button";
import { FilterFrame } from "@/components/shared/data-table/select-filter";
import { OptionSelect } from "@/components/ui/select";
import {
  type ExportEmployeesParams,
  ExportEmployeesFormat,
  LifecycleState,
  type ListEmployeesItem,
} from "@/lib/api/generated/model";
import {
  getExportEmployeesUrl,
  useListEmployees,
  useSendInvitations,
} from "@/lib/api/generated/people/people";
import { routes } from "@/lib/routes";
import { useInvalidatePeople } from "../hooks/use-invalidate-people";
import { accountKindLabels, listStatus } from "../labels";
import { InvitationLine } from "./invitation-line";
import { AccountKindFilter, CompanyDepartmentFilters } from "./people-filters";
import { type IssuedLink, LinkDeliveryDialog } from "./link-delivery-dialog";

const columns: DataTableColumn<ListEmployeesItem>[] = [
  {
    id: "name",
    header: "Name",
    sortKey: "name",
    // The row link opens the profile; a second link inside it would nest anchors (UI-41).
    cell: (p) => (
      <UserCell
        person={{
          displayName: p.name,
          pictureUrl: p.pictureUrl,
          secondary: p.jobTitle,
        }}
      />
    ),
  },
  {
    id: "state",
    header: "State",
    card: "badge",
    cell: (p) => <StatusBadge status={listStatus(p)} />,
    note: (p) => {
      if (p.state === "invited") {
        return <InvitationLine state={p.invitationState} expiresAt={p.invitationExpiresAt} />;
      }
      if (p.leavingOn !== null) {
        return (
          <>
            Last day <DateText value={p.leavingOn} />
          </>
        );
      }
      return null;
    },
  },
  {
    id: "number",
    header: "Employee number",
    sortKey: "employeeNumber",
    cell: (p) => <span className="tabular-nums">{p.employeeNumber}</span>,
  },
  {
    // The department with its company under it: one place for "where they work", and one column
    // fewer to scan.
    id: "department",
    header: "Department",
    sortKey: "department",
    cell: (p) => (
      <span className="flex min-w-0 flex-col">
        <span>{p.departmentName ?? "No department"}</span>
        <span className="text-xs text-muted-foreground">{p.companyName}</span>
      </span>
    ),
  },
  {
    id: "accountKind",
    header: "Account kind",
    card: "hidden",
    cell: (p) => accountKindLabels[p.accountKind],
  },
  {
    id: "manager",
    header: "Reporting manager",
    card: "hidden",
    cell: (p) => p.reportingManagerName ?? "None",
  },
];

const stateFilters = [
  { value: "current", label: "Invited and active" },
  { value: LifecycleState.invited, label: "Invited" },
  { value: LifecycleState.active, label: "Active" },
  { value: LifecycleState.ended, label: "Ended" },
] as const;

// The people list of the Organization area (02-rules/people.md PPL-61): filters, export of what
// the list shows (X-55) and "Invite selected" (PPL-20). Every person who can open it is an Admin,
// so the actions need no `can` flags (API-25).
export function PeoplePage() {
  const table = useTableState({
    defaultSort: "name",
    filters: { state: {}, companyId: {}, departmentId: {}, accountKind: {} },
  });
  const people = useListEmployees(table.params);
  const invite = useInviteSelected();
  const state = typeof table.filters["state"] === "string" ? table.filters["state"] : "current";

  const exportParams: ExportEmployeesParams = {
    ...table.params,
    format: ExportEmployeesFormat.csv,
  };
  const actions = (
    <>
      <ExportMenu
        csvHref={getExportEmployeesUrl({ ...exportParams, format: ExportEmployeesFormat.csv })}
        excelHref={getExportEmployeesUrl({ ...exportParams, format: ExportEmployeesFormat.xlsx })}
      />
      <Button variant="outline" asChild className={quietActionClasses}>
        <Link href={routes.admin.employeeImport}>
          <UploadMinimalisticIcon aria-hidden />
          <ActionLabel>Import</ActionLabel>
        </Link>
      </Button>
      <AddPersonButton />
    </>
  );

  return (
    <Page>
      <PageHeader title="People" actions={actions} />
      <DataTable
        columns={columns}
        query={people}
        table={table}
        searchLabel="Search people"
        filters={
          <>
            <StateFilter
              value={state}
              onChange={(value) => table.setFilter("state", value === "current" ? null : value)}
            />
            <CompanyDepartmentFilters table={table} />
            <AccountKindFilter table={table} />
          </>
        }
        emptyState={{
          icon: UsersGroupTwoRoundedIcon,
          title: "No people yet",
          action: <AddPersonButton />,
        }}
        rowHref={(p) => routes.person(p.id)}
        selection={{
          selected: invite.selected,
          onChange: invite.setSelected,
          bulkActions: (
            <Button pending={invite.pending} onClick={() => void invite.run()}>
              <LetterIcon aria-hidden />
              Invite selected
            </Button>
          ),
        }}
      />
      {invite.links !== null && (
        <LinkDeliveryDialog
          title="Invitation links"
          links={invite.links}
          onClose={() => invite.setLinks(null)}
        />
      )}
    </Page>
  );
}

function AddPersonButton() {
  return (
    <Button asChild className={primaryActionClasses}>
      <Link href={routes.admin.employeeNew}>
        <AddIcon aria-hidden />
        Add person
      </Link>
    </Button>
  );
}

// "Invite selected" (PPL-20): one request for the chosen people; without email the links are shown.
function useInviteSelected() {
  const [selected, setSelected] = useState<string[]>([]);
  const [links, setLinks] = useState<IssuedLink[] | null>(null);
  const invalidate = useInvalidatePeople();
  const invite = useSendInvitations({ mutation: { onSuccess: invalidate } });

  async function run() {
    try {
      const result = await invite.mutateAsync({
        data: { employeeIds: selected },
      });
      const shown = result.items.flatMap(({ name, delivery: { link, expiresAt } }) =>
        link === null ? [] : [{ name, link, expiresAt }],
      );
      setSelected([]);
      if (shown.length > 0) {
        setLinks(shown);
      } else {
        notify.success(
          result.items.length === 1
            ? "Invitation sent."
            : `${String(result.items.length)} invitations sent.`,
        );
      }
    } catch (error) {
      notify.problem(error);
    }
  }

  return { selected, setSelected, links, setLinks, run, pending: invite.isPending };
}

function StateFilter({ value, onChange }: { value: string; onChange: (value: string) => void }) {
  return (
    <FilterFrame label="State">
      {(control) => (
        <OptionSelect {...control} options={stateFilters} value={value} onValueChange={onChange} />
      )}
    </FilterFrame>
  );
}
