"use client";

import { UserIdIcon } from "@solar-icons/react/linear/user-id";
import Link from "next/link";
import { Avatar } from "@/components/shared/avatar";
import { DataTableFooter } from "@/components/shared/data-table/data-table-footer";
import { DataToolbar } from "@/components/shared/data-table/data-toolbar";
import { useTableState } from "@/components/shared/data-table/use-table-state";
import { EmptyState } from "@/components/shared/empty-state";
import { ErrorState } from "@/components/shared/error-state";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { Badge } from "@/components/ui/badge";
import { Card } from "@/components/ui/card";
import { linkClasses } from "@/components/ui/focus";
import { Skeleton } from "@/components/ui/skeleton";
import type { EmployeeCard } from "@/lib/api/generated/model";
import { useListDirectory } from "@/lib/api/generated/people/people";
import { routes } from "@/lib/routes";
import { cn } from "@/lib/utils";
import { CompanyDepartmentFilters } from "./people-filters";

/** One column of rows on a phone; from `sm` a grid of faces, up to four across. */
const grid = "grid grid-cols-1 gap-2 sm:grid-cols-2 sm:gap-4 lg:grid-cols-3 xl:grid-cols-4";

// The directory card (PPL-60): the picture, the name, the job title, the department and the work
// email. On a phone it is a row, so a screen holds many people; from `sm` it stands up around the
// picture. The whole card opens the profile through the name's link, and the email, drawn above
// that link, writes to the person.
function PersonCard({ person }: { person: EmployeeCard }) {
  return (
    <li className="relative flex min-w-0 items-center gap-3 rounded-xl bg-card p-4 transition-colors duration-150 ease-out hover:bg-muted sm:flex-col sm:gap-4 sm:p-6 sm:text-center">
      <Avatar
        name={person.name}
        pictureUrl={person.pictureUrl}
        size={64}
        decorative
        className="max-sm:size-10 max-sm:text-sm"
      />
      <div className="flex min-w-0 flex-1 flex-col text-sm sm:w-full sm:items-center sm:gap-1">
        <Link
          href={routes.person(person.id)}
          className={cn(linkClasses, "max-w-full truncate after:absolute after:inset-0")}
        >
          {person.name}
        </Link>
        <span className="max-w-full truncate text-muted-foreground">
          {person.jobTitle}
          {person.departmentName === null ? null : (
            <span className="sm:hidden"> · {person.departmentName}</span>
          )}
        </span>
        {person.departmentName === null ? null : (
          <Badge variant="secondary" className="max-w-full max-sm:hidden sm:mt-1">
            <span className="truncate">{person.departmentName}</span>
          </Badge>
        )}
        <a
          href={`mailto:${person.workEmail}`}
          className={cn(
            linkClasses,
            "relative z-10 max-w-full self-start truncate text-xs font-normal text-muted-foreground hover:text-foreground sm:mt-2 sm:self-center",
          )}
        >
          {person.workEmail}
        </a>
      </div>
    </li>
  );
}

function CardsSkeleton() {
  return (
    <div aria-hidden className={grid}>
      {["a", "b", "c", "d", "e", "f", "g", "h"].map((key) => (
        <Skeleton key={key} className="h-20 rounded-xl sm:h-56" />
      ))}
    </div>
  );
}

// The directory: everyone whose employment has not ended, for anyone signed in (02-rules/people.md
// PPL-60). Only card fields are shown; the private profile is on the person's page.
export function DirectoryPage() {
  const table = useTableState({
    defaultSort: "name",
    filters: { companyId: {}, departmentId: {} },
  });
  const people = useListDirectory(table.params);
  const total = people.data?.total ?? 0;

  return (
    <Page busy={people.isPending}>
      <PageHeader title="Directory" description="Everyone in the organization." />
      <div className="flex flex-col gap-4">
        <DataToolbar
          table={table}
          searchLabel="Search people"
          filters={<CompanyDepartmentFilters table={table} />}
          columns={[]}
        />
        {people.isPending ? (
          <CardsSkeleton />
        ) : people.isError ? (
          <ErrorState error={people.error} onRetry={() => void people.refetch()} />
        ) : total === 0 ? (
          <Card>
            {table.narrowed ? (
              <EmptyState
                variant="no-results"
                title="Nothing matches the search or filters."
                onClearFilters={table.clearFilters}
              />
            ) : (
              <EmptyState icon={UserIdIcon} title="No one is in the directory yet" />
            )}
          </Card>
        ) : (
          <ul aria-label="People" className={grid}>
            {people.data.items.map((person) => (
              <PersonCard key={person.id} person={person} />
            ))}
          </ul>
        )}
        {total > 0 ? <DataTableFooter table={table} total={total} /> : null}
      </div>
    </Page>
  );
}
