import { type QueryClient, type QueryKey, useQueryClient } from "@tanstack/react-query";
import {
  getGetLoanQueryKey,
  getGetMyPayQueryKey,
  getGetMyPayslipPreviewQueryKey,
  getGetPayStructureQueryKey,
  getGetPayslipPreviewQueryKey,
  getListLoanTypeOptionsQueryKey,
  getListLoanTypesQueryKey,
  getListLoansQueryKey,
  getListMyLoansQueryKey,
  getListPayStructuresQueryKey,
  getListSalaryComponentOptionsQueryKey,
  getListSalaryComponentsQueryKey,
} from "@/lib/api/generated/compensation/compensation";

type Invalidation = {
  lists: QueryKey[];
  records: ((id: string) => QueryKey)[];
};

function invalidate(client: QueryClient, { lists, records }: Invalidation) {
  const prefixes = records.map((key) => String(key("__id__")[0]).split("__id__")[0] ?? "");
  return Promise.all([
    ...lists.map((queryKey) => client.invalidateQueries({ queryKey })),
    client.invalidateQueries({
      predicate: ({ queryKey: [path] }) =>
        typeof path === "string" && prefixes.some((prefix) => path.startsWith(prefix)),
    }),
  ]);
}

const payStructureReads: Invalidation = {
  lists: [getListPayStructuresQueryKey(), getGetMyPayQueryKey(), getGetMyPayslipPreviewQueryKey()],
  records: [getGetPayStructureQueryKey, getGetPayslipPreviewQueryKey],
};

const salaryComponentReads: Invalidation = {
  lists: [getListSalaryComponentsQueryKey(), getListSalaryComponentOptionsQueryKey()],
  records: [],
};

const loanReads: Invalidation = {
  lists: [getListLoansQueryKey(), getListMyLoansQueryKey()],
  records: [getGetLoanQueryKey],
};

const loanTypeReads: Invalidation = {
  lists: [getListLoanTypesQueryKey(), getListLoanTypeOptionsQueryKey()],
  records: [],
};

/** After changing a salary component: catalogue, options, and pay structures/previews (names/active flags). */
export function useInvalidateSalaryComponents() {
  const queryClient = useQueryClient();
  return () =>
    invalidate(queryClient, {
      lists: [...salaryComponentReads.lists, ...payStructureReads.lists],
      records: payStructureReads.records,
    });
}

/** After editing a person's basic salary, payment method, or component assignments. */
export function useInvalidatePayStructures() {
  const queryClient = useQueryClient();
  return () =>
    invalidate(queryClient, {
      lists: [...payStructureReads.lists, getListSalaryComponentsQueryKey()],
      records: payStructureReads.records,
    });
}

/** After creating, editing, or deleting a loan type. */
export function useInvalidateLoanTypes() {
  const queryClient = useQueryClient();
  return () =>
    invalidate(queryClient, {
      lists: [...loanTypeReads.lists, ...loanReads.lists],
      records: loanReads.records,
    });
}

/** After requesting, editing, withdrawing, deciding, or progressing a loan. */
export function useInvalidateLoans() {
  const queryClient = useQueryClient();
  return () =>
    invalidate(queryClient, {
      lists: [...loanReads.lists, getListLoanTypesQueryKey()],
      records: loanReads.records,
    });
}
