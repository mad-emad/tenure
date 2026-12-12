import { z } from "zod";
import {
  CandidateTaskStatus,
  PaymentMethod,
  WorkType,
  TimeType,
  type CreateCandidateRequest,
  type CreateCandidateTaskRequest,
  type JobOfferInput,
  type RecordCandidateTaskFeedbackRequest,
  type UpdateJobOfferPayRequest,
  type RecordJobOfferAnswerRequest,
} from "@/lib/api/generated/model";
const title = z.string().trim().min(1, "Enter a job title.").max(100);
const name = z.string().trim().min(1, "Enter a name.").max(200);
const date = z.iso.date({ error: "Choose a date." });
const group = {
  jobTitle: title,
  departmentId: z.string(),
};
export const candidateSchema = z.object({
  ...group,
  name,
  email: z.string().trim().pipe(z.email().max(254)),
  phone: z.string().trim().max(30),
}) satisfies z.ZodType<CreateCandidateRequest>;
export const taskSchema = z
  .object({
    name,
    description: z.string().trim().max(2000),
    startsOn: date,
    endsOn: date,
    feedbackProviderId: z.string().nullable(),
  })
  .refine((task) => task.endsOn >= task.startsOn, {
    message: "Choose an end date on or after the start date.",
    path: ["endsOn"],
  }) satisfies z.ZodType<CreateCandidateTaskRequest>;
export const feedbackSchema = z
  .object({ status: z.enum(CandidateTaskStatus), feedback: z.string().trim().max(2000) })
  .refine(
    (input) => input.feedback !== "" || !(input.status === "passed" || input.status === "failed"),
    { path: ["feedback"], message: "Explain the result." },
  ) satisfies z.ZodType<RecordCandidateTaskFeedbackRequest>;
export const offerSchema = z.object({
  ...group,
  companyId: z.string().min(1, "Choose a company."),
  workType: z.enum(WorkType),
  timeType: z.enum(TimeType),
  joiningDate: date,
  validUntil: date,
}) satisfies z.ZodType<JobOfferInput>;
export const paySchema = z.object({
  basicSalary: z.number().min(0).nullable(),
  paymentMethod: z.enum(PaymentMethod),
}) satisfies z.ZodType<UpdateJobOfferPayRequest>;
export const answerSchema = z.object({
  answer: z.enum(["accepted", "declined"], { error: "Choose the candidate's response." }),
  note: z.string().trim().max(500),
});
export function toAnswer({
  answer,
  note,
}: z.output<typeof answerSchema>): RecordJobOfferAnswerRequest {
  return { accepted: answer === "accepted", note };
}
export function withDepartment<T extends { departmentId: string }>(
  values: T,
): Omit<T, "departmentId"> & { departmentId: string | null } {
  const { departmentId, ...rest } = values;
  return { ...rest, departmentId: departmentId === "none" ? null : departmentId };
}
export function options<T extends string>(values: Record<string, T>) {
  return Object.values(values).map((value) => ({ value, label: label(value) }));
}
export function label(value: string) {
  return (
    value.charAt(0).toUpperCase() +
    value.slice(1).replaceAll(/[A-Z]/gu, (letter) => " " + letter.toLowerCase())
  );
}
