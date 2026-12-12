import { withDepartment, toAnswer } from "./schemas";
import { expect, it } from "vitest";
import {
  feedbackSchema,
  taskSchema,
  candidateSchema,
  answerSchema,
  paySchema,
  offerSchema,
} from "./schemas";
it.each(["passed", "failed"])("requires feedback for %s", (status) => {
  expect(feedbackSchema.safeParse({ status, feedback: " " }).success).toBe(false);
  expect(feedbackSchema.safeParse({ status, feedback: "Good reasoning" }).success).toBe(true);
});
it("accepts one-day tasks and refuses inverted dates", () => {
  const task = {
    name: "Review",
    description: "",
    startsOn: "2027-04-02",
    endsOn: "2027-04-02",
    feedbackProviderId: null,
  };
  expect(taskSchema.safeParse(task).success).toBe(true);
  expect(taskSchema.safeParse({ ...task, endsOn: "2027-04-01" }).success).toBe(false);
});
it("keeps compensation out of candidate and offer requests", () => {
  const fields = {
    name: "Eli",
    email: "eli@example.test",
    phone: "",
    jobTitle: "Developer",
    departmentId: "none",
    basicSalary: 19,
  };
  expect(withDepartment(candidateSchema.parse(fields)).departmentId).toBeNull();
  expect(
    offerSchema.parse({
      ...fields,
      companyId: "a",
      timeType: "fullTime",
      workType: "permanent",
      validUntil: "2027-01-01",
      joiningDate: "2027-02-01",
    }),
  ).not.toHaveProperty("basicSalary");
  expect(paySchema.safeParse({ basicSalary: -1, paymentMethod: "cash" }).success).toBe(false);
  expect(toAnswer(answerSchema.parse({ answer: "declined", note: " No " }))).toEqual({
    accepted: false,
    note: "No",
  });
});
it("asks for the candidate's response when none is chosen", () => {
  const result = answerSchema.safeParse({ note: "" });
  expect(result.success).toBe(false);
  expect(result.error?.issues[0]?.message).toBe("Choose the candidate's response.");
});
