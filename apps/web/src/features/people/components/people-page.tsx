"use client";

import { LetterIcon } from "@solar-icons/react/linear/letter";
import { ImportIcon } from "@solar-icons/react/linear/import";
import { AddCircleIcon } from "@solar-icons/react/linear/add-circle";
import { UsersGroupTwoRoundedIcon } from "@solar-icons/react/linear/users-group-two-rounded";
import { DownloadMinimalisticIcon } from "@solar-icons/react/linear/download-minimalistic";
import Link from "next/link";
import { useState } from "react";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import { useTableState } from "@/components/shared/data-table/use-table-state";
import { DateText } from "@/components/shared/format";
import { notify } from "@/components/shared/notify";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { StatusBadge } from "@/components/shared/status-badge";
import { UserCell } from "@/components/shared/user-cell";
import { Button } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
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
import { accountKindLabels, personStatus } from "../labels";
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
    cell: (p) => (
      <span className="flex flex-col gap-1">
        <StatusBadge status={personStatus(p.state, p.accessSuspended)} />
        {p.leavingOn !== null && (
          <span className="text-xs text-muted-foreground">
            Leaving on <DateText value={p.leavingOn} />
          </span>
        )}
        {p.state === "invited" && (
          <span className="text-xs text-muted-foreground">
            <InvitationLine state={p.invitationState} expiresAt={p.invitationExpiresAt} />
          </span>
        )}
      </span>
    ),
  },
  {
    id: "number",
    header: "Employee number",
    sortKey: "employeeNumber",
    cell: (p) => p.employeeNumber,
  },
  {
    id: "company",
    header: "Company",
    sortKey: "company",
    hideable: true,
    cell: (p) => p.companyName,
  },
  {
    id: "department",
    header: "Department",
    sortKey: "department",
    hideable: true,
    cell: (p) => p.departmentName ?? "None",
  },
  {
    id: "accountKind",
    header: "Account kind",
    hideable: true,
    cell: (p) => accountKindLabels[p.accountKind],
  },
  {
    id: "manager",
    header: "Reporting manager",
    hideable: true,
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
      <ExportMenu params={exportParams} />
      <Button variant="outline" asChild>
        <Link href={routes.admin.employeeImport}>
          <ImportIcon aria-hidden />
          Import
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
    <Button asChild>
      <Link href={routes.admin.employeeNew}>
        <AddCircleIcon aria-hidden />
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

// The export takes the list's filters (API-64); the browser downloads it as a plain link.
function ExportMenu({ params }: { params: ExportEmployeesParams }) {
  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>
        <Button variant="outline">
          <DownloadMinimalisticIcon aria-hidden />
          Export
        </Button>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="end">
        <DropdownMenuItem asChild>
          <a
            href={getExportEmployeesUrl({ ...params, format: ExportEmployeesFormat.csv })}
            download
          >
            CSV
          </a>
        </DropdownMenuItem>
        <DropdownMenuItem asChild>
          <a
            href={getExportEmployeesUrl({ ...params, format: ExportEmployeesFormat.xlsx })}
            download
          >
            Excel
          </a>
        </DropdownMenuItem>
      </DropdownMenuContent>
    </DropdownMenu>
  );
}
