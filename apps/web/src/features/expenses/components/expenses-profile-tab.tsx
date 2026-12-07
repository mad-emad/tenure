"use client";

import { useSession } from "@/lib/session/session-provider";
import { ExpenseRequestsTable } from "./expense-requests-table";

export function ExpensesProfileTab({ employeeId }: { employeeId: string }) {
  const { user, capabilities } = useSession();
  const scope =
    user.employeeId === employeeId ? "mine" : capabilities.isAdmin ? "organization" : "team";
  return (
    <section aria-labelledby="expenses-profile-title" className="flex min-w-0 flex-col gap-4">
      <h2 id="expenses-profile-title" className="text-lg font-semibold">
        Expenses
      </h2>
      <ExpenseRequestsTable scope={scope} employeeId={employeeId} />
    </section>
  );
}
