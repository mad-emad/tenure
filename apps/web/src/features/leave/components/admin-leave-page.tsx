"use client";

import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { RouteTabs } from "@/components/shared/route-tabs";
import { routes } from "@/lib/routes";
import { LeaveRequestsTable } from "./leave-requests-table";

export function AdminLeavePage() {
  return (
    <Page variant="wide">
      <PageHeader title="Leave requests" tabs={<RouteTabs of={routes.admin.leave} />} />
      <LeaveRequestsTable organization />
    </Page>
  );
}
