// @vitest-environment happy-dom
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { cleanup, renderHook } from "@testing-library/react";
import type { ReactNode } from "react";
import { afterEach, describe, expect, it } from "vitest";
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
import { getListDepartmentsQueryKey } from "@/lib/api/generated/organization/organization";
import {
  useInvalidateLoans,
  useInvalidateLoanTypes,
  useInvalidatePayStructures,
  useInvalidateSalaryComponents,
} from "./use-invalidate-compensation";

afterEach(cleanup);

const payStructures = getListPayStructuresQueryKey({ page: 1 });
const myPay = getGetMyPayQueryKey();
const myPreview = getGetMyPayslipPreviewQueryKey();
const personPay = getGetPayStructureQueryKey("emp-1");
const personPreview = getGetPayslipPreviewQueryKey("emp-1");
const components = getListSalaryComponentsQueryKey({ kind: "earning" });
const componentOptions = getListSalaryComponentOptionsQueryKey();
const loans = getListLoansQueryKey({ status: "waiting" });
const myLoans = getListMyLoansQueryKey();
const loan = getGetLoanQueryKey("loan-1");
const loanTypes = getListLoanTypesQueryKey();
const loanTypeOptions = getListLoanTypeOptionsQueryKey();
const departments = getListDepartmentsQueryKey();

const all = [
  payStructures,
  myPay,
  myPreview,
  personPay,
  personPreview,
  components,
  componentOptions,
  loans,
  myLoans,
  loan,
  loanTypes,
  loanTypeOptions,
  departments,
];

function seededClient() {
  const client = new QueryClient();
  for (const key of all) {
    client.setQueryData(key, {});
  }
  return client;
}

async function run(client: QueryClient, hook: () => () => Promise<unknown>) {
  const wrapper = ({ children }: { children: ReactNode }) => (
    <QueryClientProvider client={client}>{children}</QueryClientProvider>
  );
  const { result } = renderHook(hook, { wrapper });
  await result.current();
}

const invalidated = (client: QueryClient) =>
  all.filter((key) => client.getQueryState(key)?.isInvalidated).map((key) => key[0]);

describe("compensation invalidation (WEB-18)", () => {
  it("salary component changes refresh catalogue, options and pay reads, not loans or departments", async () => {
    const client = seededClient();
    await run(client, useInvalidateSalaryComponents);
    expect(invalidated(client)).toEqual([
      payStructures[0],
      myPay[0],
      myPreview[0],
      personPay[0],
      personPreview[0],
      components[0],
      componentOptions[0],
    ]);
  });

  it("pay structure changes refresh pay reads and component people counts, not loans", async () => {
    const client = seededClient();
    await run(client, useInvalidatePayStructures);
    expect(invalidated(client)).toEqual([
      payStructures[0],
      myPay[0],
      myPreview[0],
      personPay[0],
      personPreview[0],
      components[0],
    ]);
  });

  it("loan type changes refresh loan types, options and loans, not pay structures", async () => {
    const client = seededClient();
    await run(client, useInvalidateLoanTypes);
    expect(invalidated(client)).toEqual([
      loans[0],
      myLoans[0],
      loan[0],
      loanTypes[0],
      loanTypeOptions[0],
    ]);
  });

  it("loan changes refresh loans and loan type counts, not pay structures", async () => {
    const client = seededClient();
    await run(client, useInvalidateLoans);
    expect(invalidated(client)).toEqual([loans[0], myLoans[0], loan[0], loanTypes[0]]);
  });
});
