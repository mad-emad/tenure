// @vitest-environment happy-dom
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { cleanup, renderHook } from "@testing-library/react";
import type { ReactNode } from "react";
import { afterEach, describe, expect, it } from "vitest";
import {
  getGetAttendanceCorrectionQueryKey,
  getGetMyAttendanceQueryKey,
  getGetPersonAttendanceQueryKey,
  getListAttendanceDaysQueryKey,
  getListHolidaySetsQueryKey,
  getListMyAttendanceCorrectionsQueryKey,
  getListShiftOptionsQueryKey,
  getListTeamAttendanceDaysQueryKey,
} from "@/lib/api/generated/attendance/attendance";
import { getListDepartmentsQueryKey } from "@/lib/api/generated/organization/organization";
import { useInvalidateAttendance, useInvalidateCorrections } from "./use-invalidate-attendance";
import { useInvalidateShifts } from "./use-invalidate-shifts";

afterEach(cleanup);

const mine = getGetMyAttendanceQueryKey({ from: "2027-03-01" });
const list = getListAttendanceDaysQueryKey({ page: 2 });
const person = getGetPersonAttendanceQueryKey("riley");
const team = getListTeamAttendanceDaysQueryKey();
const correction = getGetAttendanceCorrectionQueryKey("c1");
const myCorrections = getListMyAttendanceCorrectionsQueryKey();
const shiftOptions = getListShiftOptionsQueryKey();
const sets = getListHolidaySetsQueryKey();
const departments = getListDepartmentsQueryKey();
const all = [mine, list, person, team, correction, myCorrections, shiftOptions, sets, departments];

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

describe("attendance invalidation (WEB-18)", () => {
  it("a punch change refreshes every attendance read and nothing else", async () => {
    const client = seededClient();
    await run(client, useInvalidateAttendance);
    expect(invalidated(client)).toEqual([mine[0], list[0], person[0], team[0]]);
  });

  it("a correction refreshes the correction reads and the days", async () => {
    const client = seededClient();
    await run(client, useInvalidateCorrections);
    expect(invalidated(client)).toEqual([
      mine[0],
      list[0],
      person[0],
      team[0],
      correction[0],
      myCorrections[0],
    ]);
  });

  it("a shift change refreshes shifts, holiday sets and the days, not departments", async () => {
    const client = seededClient();
    await run(client, useInvalidateShifts);
    expect(invalidated(client)).toEqual([
      mine[0],
      list[0],
      person[0],
      team[0],
      shiftOptions[0],
      sets[0],
    ]);
  });
});
