// @vitest-environment happy-dom
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { cleanup, renderHook } from "@testing-library/react";
import type { ReactNode } from "react";
import { afterEach, describe, expect, it } from "vitest";
import {
  getGetAttendanceCorrectionQueryKey,
  getGetHolidaySetQueryKey,
  getGetMyAttendanceQueryKey,
  getGetMyShiftQueryKey,
  getGetPersonAttendanceQueryKey,
  getGetShiftQueryKey,
  getListAttendanceCorrectionsQueryKey,
  getListAttendanceDaysQueryKey,
  getListHolidaySetsQueryKey,
  getListMyAttendanceCorrectionsQueryKey,
  getListShiftAssignmentsQueryKey,
  getListShiftOptionsQueryKey,
  getListTeamAttendanceCorrectionsQueryKey,
  getListTeamAttendanceDaysQueryKey,
} from "@/lib/api/generated/attendance/attendance";
import { getListDepartmentsQueryKey } from "@/lib/api/generated/organization/organization";
import { useInvalidateAttendance, useInvalidateCorrections } from "./use-invalidate-attendance";
import { useInvalidateShifts } from "./use-invalidate-shifts";

afterEach(cleanup);

const mine = getGetMyAttendanceQueryKey({ from: "2027-03-01" });
const list = getListAttendanceDaysQueryKey({ page: 2 });
const person = getGetPersonAttendanceQueryKey("riley");
const otherPerson = getGetPersonAttendanceQueryKey("morgan", { from: "2027-02-01" });
const team = getListTeamAttendanceDaysQueryKey();
const correction = getGetAttendanceCorrectionQueryKey("c1");
const myCorrections = getListMyAttendanceCorrectionsQueryKey();
const teamCorrections = getListTeamAttendanceCorrectionsQueryKey({ status: "waiting" });
const allCorrections = getListAttendanceCorrectionsQueryKey({ page: 3 });
const shift = getGetShiftQueryKey("s1");
const shiftOptions = getListShiftOptionsQueryKey();
const changes = getListShiftAssignmentsQueryKey({ employeeId: "riley" });
const myShift = getGetMyShiftQueryKey();
const sets = getListHolidaySetsQueryKey();
const set = getGetHolidaySetQueryKey("h1");
const departments = getListDepartmentsQueryKey();
const all = [
  mine,
  list,
  person,
  otherPerson,
  team,
  correction,
  myCorrections,
  teamCorrections,
  allCorrections,
  shift,
  shiftOptions,
  changes,
  myShift,
  sets,
  set,
  departments,
];
const days = [mine[0], list[0], person[0], otherPerson[0], team[0]];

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
  it("a punch change refreshes every attendance read, every person's included, and nothing else", async () => {
    const client = seededClient();
    await run(client, useInvalidateAttendance);
    expect(invalidated(client)).toEqual(days);
  });

  it("a correction refreshes the three correction lists, the record and the days", async () => {
    const client = seededClient();
    await run(client, useInvalidateCorrections);
    expect(invalidated(client)).toEqual([
      ...days,
      correction[0],
      myCorrections[0],
      teamCorrections[0],
      allCorrections[0],
    ]);
  });

  it("a shift change refreshes shifts, shift changes, holiday sets and the days, not departments", async () => {
    const client = seededClient();
    await run(client, useInvalidateShifts);
    expect(invalidated(client)).toEqual([
      ...days,
      shift[0],
      shiftOptions[0],
      changes[0],
      myShift[0],
      sets[0],
      set[0],
    ]);
  });
});
