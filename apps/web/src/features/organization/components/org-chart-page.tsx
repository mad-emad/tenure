"use client";

import { UsersGroupRoundedIcon } from "@solar-icons/react/linear/users-group-rounded";
import type { UseQueryResult } from "@tanstack/react-query";
import { parseAsString, useQueryStates } from "nuqs";
import { ComboboxFilter } from "@/components/shared/data-table/select-filter";
import { EmptyState } from "@/components/shared/empty-state";
import { ErrorState } from "@/components/shared/error-state";
import { OrgChart, type OrgView, OrgViewToggle, useOrgView } from "@/components/shared/org-chart";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { Card } from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";
import {
  useGetOrgChart,
  useListCompanyOptions,
  useListDepartmentOptions,
} from "@/lib/api/generated/organization/organization";
import type { GetOrgChartNode } from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";
import { useSession } from "@/lib/session/session-provider";
import { buildOrgTree } from "../org-tree";

const filterParsers = { companyId: parseAsString, departmentId: parseAsString };
type Filters = { companyId: string | null; departmentId: string | null };

function ChartFilters({
  filters,
  onChange,
}: {
  filters: Filters;
  onChange: (next: Partial<Filters>) => void;
}) {
  const companies = useListCompanyOptions();
  const departments = useListDepartmentOptions();
  return (
    <>
      <ComboboxFilter
        label="Company"
        allLabel="Every company"
        searchPlaceholder="Search companies"
        options={(companies.data ?? []).map((c) => ({ value: c.id, label: c.name }))}
        loading={companies.isPending}
        value={filters.companyId}
        onChange={(companyId) => onChange({ companyId })}
      />
      <ComboboxFilter
        label="Department"
        allLabel="Every department"
        searchPlaceholder="Search departments"
        options={(departments.data ?? []).map((d) => ({ value: d.id, label: d.name }))}
        loading={departments.isPending}
        value={filters.departmentId}
        onChange={(departmentId) => onChange({ departmentId })}
      />
    </>
  );
}

function ChartBody({
  chart,
  view,
  narrowed,
  onClearFilters,
}: {
  chart: UseQueryResult<GetOrgChartNode[]>;
  view: OrgView;
  narrowed: boolean;
  onClearFilters: () => void;
}) {
  const { organization } = useSession();
  if (chart.isPending) {
    return <Skeleton className="h-canvas min-h-96 w-full rounded-xl" />;
  }
  if (chart.isError) {
    return <ErrorState variant="page" error={chart.error} onRetry={() => void chart.refetch()} />;
  }
  if (chart.data.length === 0) {
    return (
      <Card>
        <EmptyState
          variant={narrowed ? "no-results" : "no-data"}
          icon={UsersGroupRoundedIcon}
          title={narrowed ? "Nobody matches these filters" : "Nobody is here yet"}
          onClearFilters={narrowed ? onClearFilters : undefined}
        />
      </Card>
    );
  }
  return (
    <OrgChart
      roots={buildOrgTree(chart.data, routes.person)}
      organizationName={organization.name}
      view={view}
    />
  );
}

// The org chart for anyone signed in (ORG-36, ORG-37): every person whose employment has not
// ended, filtered by company and department, with the filters in the URL so a view can be shared.
export function OrgChartPage() {
  const [filters, setFilters] = useQueryStates(filterParsers, { history: "push" });
  const chart = useGetOrgChart({
    companyId: filters.companyId ?? undefined,
    departmentId: filters.departmentId ?? undefined,
  });
  const [view, setView] = useOrgView();
  const count = chart.data?.length ?? 0;

  return (
    <Page>
      <PageHeader
        title="Org chart"
        description={
          count === 0 ? undefined : `${String(count)} ${count === 1 ? "person" : "people"}`
        }
      />
      {/* One row: the filters at the start and the view switch at the end, on the fields' foot.
          On a phone the two filters share a line, each naming itself in its field, and the view
          switch spans the line under them, a half under each. */}
      <div
        className="grid grid-cols-2 gap-2 sm:flex sm:items-end [&_label]:sr-only"
        data-print="hide"
      >
        <ChartFilters filters={filters} onChange={(next) => void setFilters(next)} />
        <OrgViewToggle
          view={view}
          onChange={setView}
          className="col-span-2 max-sm:w-full max-sm:*:flex-1 sm:ms-auto"
        />
      </div>
      <ChartBody
        chart={chart}
        view={view}
        narrowed={filters.companyId !== null || filters.departmentId !== null}
        onClearFilters={() => void setFilters({ companyId: null, departmentId: null })}
      />
    </Page>
  );
}
