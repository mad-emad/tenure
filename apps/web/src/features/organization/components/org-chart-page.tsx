"use client";

import { UsersGroupRoundedIcon } from "@solar-icons/react/linear/users-group-rounded";
import { parseAsString, useQueryStates } from "nuqs";
import { ComboboxFilter } from "@/components/shared/data-table/select-filter";
import { EmptyState } from "@/components/shared/empty-state";
import { ErrorState } from "@/components/shared/error-state";
import { OrgChart } from "@/components/shared/org-chart";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { Skeleton } from "@/components/ui/skeleton";
import {
  useGetOrgChart,
  useListCompanyOptions,
  useListDepartmentOptions,
} from "@/lib/api/generated/organization/organization";
import { routes } from "@/lib/routes";
import { useSession } from "@/lib/session/session-provider";
import { buildOrgTree } from "../org-tree";

const filterParsers = { companyId: parseAsString, departmentId: parseAsString };

// The org chart for anyone signed in (ORG-36, ORG-37): every person whose employment has not
// ended, filtered by company and department, with the filters in the URL so a view can be shared.
export function OrgChartPage() {
  const { organization } = useSession();
  const [filters, setFilters] = useQueryStates(filterParsers, { history: "push" });
  const chart = useGetOrgChart({
    companyId: filters.companyId ?? undefined,
    departmentId: filters.departmentId ?? undefined,
  });
  const companies = useListCompanyOptions();
  const departments = useListDepartmentOptions();
  const narrowed = filters.companyId !== null || filters.departmentId !== null;

  return (
    <Page>
      <PageHeader title="Org chart" />
      <div className="flex flex-col gap-2 sm:flex-row" data-print="hide">
        <ComboboxFilter
          label="Company"
          allLabel="Every company"
          searchPlaceholder="Search companies"
          options={(companies.data ?? []).map((c) => ({ value: c.id, label: c.name }))}
          loading={companies.isPending}
          value={filters.companyId}
          onChange={(companyId) => void setFilters({ companyId })}
        />
        <ComboboxFilter
          label="Department"
          allLabel="Every department"
          searchPlaceholder="Search departments"
          options={(departments.data ?? []).map((d) => ({ value: d.id, label: d.name }))}
          loading={departments.isPending}
          value={filters.departmentId}
          onChange={(departmentId) => void setFilters({ departmentId })}
        />
      </div>
      {chart.isPending ? (
        <Skeleton className="h-canvas min-h-96 w-full" />
      ) : chart.isError ? (
        <ErrorState variant="page" error={chart.error} onRetry={() => void chart.refetch()} />
      ) : chart.data.length === 0 ? (
        <EmptyState
          variant={narrowed ? "no-results" : "no-data"}
          icon={UsersGroupRoundedIcon}
          title={narrowed ? "Nobody matches these filters" : "Nobody is here yet"}
          onClearFilters={
            narrowed ? () => void setFilters({ companyId: null, departmentId: null }) : undefined
          }
        />
      ) : (
        <OrgChart
          roots={buildOrgTree(chart.data, routes.person)}
          organizationName={organization.name}
        />
      )}
    </Page>
  );
}
