"use client";

import Link from "next/link";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { RouteTabs } from "@/components/shared/route-tabs";
import { Button } from "@/components/ui/button";
import { routes } from "@/lib/routes";
import { ExpenseRequestsTable } from "./expense-requests-table";

export function ExpenseRequestsPage({ organization = false }: { organization?: boolean }) {
  return (
    <Page variant="wide">
      <PageHeader
        title={organization ? "Expense requests" : "My expenses"}
        tabs={organization ? <RouteTabs of={routes.admin.expenses} /> : undefined}
        actions={
          organization ? undefined : (
            <Button asChild>
              <Link href={routes.expenseNew}>New expense request</Link>
            </Button>
          )
        }
      />
      <ExpenseRequestsTable scope={organization ? "organization" : "mine"} />
    </Page>
  );
}
