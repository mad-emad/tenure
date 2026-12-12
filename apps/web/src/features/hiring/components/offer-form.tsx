"use client";

import { withDepartment, toAnswer } from "../schemas";
import { zodResolver } from "@hookform/resolvers/zod";
import { useForm } from "react-hook-form";
import { Field } from "@/components/shared/field";
import { FormDialog } from "@/components/shared/form-dialog";
import { DateField } from "@/components/shared/date-fields";
import {
  useListCompanyOptions,
  useListDepartmentOptions,
} from "@/lib/api/generated/organization/organization";
import {
  useCreateJobOffer,
  useUpdateJobOffer,
  useRecordJobOfferAnswer,
  useUpdateJobOfferPay,
} from "@/lib/api/generated/hiring/hiring";
import {
  WorkType,
  TimeType,
  PaymentMethod,
  type CandidateDetailResponse,
  type JobOfferResponse,
  type JobOfferPayResponse,
} from "@/lib/api/generated/model";
import { applyProblemDetails, refreshOnStateChanged } from "@/lib/api/problem";
import { options, offerSchema, paySchema, answerSchema } from "../schemas";
import { useInvalidateHiring } from "../hooks/use-invalidate-hiring";
type Dialog = { close: () => void };
function defaults(candidate: CandidateDetailResponse) {
  const { offer } = candidate;
  if (!offer)
    return {
      jobTitle: candidate.jobTitle,
      companyId: "",
      departmentId: candidate.department?.id ?? "none",
      workType: WorkType.permanent,
      timeType: TimeType.fullTime,
      joiningDate: "",
      validUntil: "",
    };
  return {
    jobTitle: offer.jobTitle,
    companyId: offer.company.id,
    departmentId: offer.department?.id ?? "none",
    workType: offer.workType,
    timeType: offer.timeType,
    joiningDate: offer.joiningDate,
    validUntil: offer.validUntil,
  };
}
export function OfferForm({ candidate, close }: Dialog & { candidate: CandidateDetailResponse }) {
  const departments = useListDepartmentOptions(),
    companies = useListCompanyOptions();
  const create = useCreateJobOffer(),
    update = useUpdateJobOffer();
  const { id, offer } = candidate;
  const refresh = useInvalidateHiring(id, offer?.id);
  const form = useForm({ resolver: zodResolver(offerSchema), defaultValues: defaults(candidate) });
  return (
    <FormDialog
      open
      onOpenChange={(open) => {
        if (!open) close();
      }}
      title={offer ? "Edit offer" : "Create offer"}
      form={form}
      submitLabel="Save draft"
      onSubmit={async (values) => {
        const data = withDepartment(values);
        try {
          if (offer) await update.mutateAsync({ id: offer.id, data });
          else await create.mutateAsync({ id, data });
          await refresh();
          close();
        } catch (error) {
          refreshOnStateChanged(error, refresh);
          applyProblemDetails(form, error);
        }
      }}
    >
      <Field variant="text" name="jobTitle" label="Job title" control={form.control} required />
      <Field
        variant="select"
        name="companyId"
        label="Company"
        control={form.control}
        required
        options={(companies.data ?? []).map((company) => ({
          value: company.id,
          label: company.name,
        }))}
      />
      <Field
        variant="select"
        name="departmentId"
        label="Department"
        control={form.control}
        options={[
          { value: "none", label: "No department" },
          ...(departments.data ?? []).map((dept) => ({ value: dept.id, label: dept.name })),
        ]}
      />
      <Field
        variant="select"
        name="workType"
        label="Employment type"
        control={form.control}
        options={options(WorkType)}
        required
      />
      <Field
        variant="select"
        name="timeType"
        label="Schedule"
        control={form.control}
        options={options(TimeType)}
        required
      />
      <DateField name="joiningDate" label="Joining date" control={form.control} required />
      <DateField name="validUntil" label="Valid until" control={form.control} required />
    </FormDialog>
  );
}
export function AnswerForm({ offer, close }: Dialog & { offer: JobOfferResponse }) {
  const record = useRecordJobOfferAnswer();
  const refresh = useInvalidateHiring(offer.candidateId, offer.id);
  const form = useForm({ resolver: zodResolver(answerSchema), defaultValues: { note: "" } });
  return (
    <FormDialog
      open
      onOpenChange={(open) => {
        if (!open) close();
      }}
      form={form}
      title="Record offer response"
      description="This response is final."
      submitLabel="Record response"
      onSubmit={async (data) => {
        try {
          await record.mutateAsync({ id: offer.id, data: toAnswer(data) });
          await refresh();
          close();
        } catch (error) {
          refreshOnStateChanged(error, refresh);
          applyProblemDetails(form, error);
        }
      }}
    >
      <Field
        variant="radio-group"
        name="answer"
        label="Candidate response"
        required
        control={form.control}
        options={[
          { label: "Accepted", value: "accepted" },
          { label: "Declined", value: "declined" },
        ]}
      />
      <Field variant="textarea" name="note" label="Note" control={form.control} />
    </FormDialog>
  );
}
export function PayForm({
  candidateId,
  pay,
  close,
}: Dialog & { candidateId: string; pay: JobOfferPayResponse }) {
  const update = useUpdateJobOfferPay();
  const refresh = useInvalidateHiring(candidateId, pay.offerId);
  const form = useForm({
    resolver: zodResolver(paySchema),
    defaultValues: { basicSalary: pay.basicSalary, paymentMethod: pay.paymentMethod },
  });
  return (
    <FormDialog
      open
      onOpenChange={(open) => {
        if (!open) close();
      }}
      title="Offer pay"
      form={form}
      submitLabel="Save pay"
      onSubmit={async (data) => {
        try {
          await update.mutateAsync({ id: pay.offerId, data });
          await refresh();
          close();
        } catch (error) {
          refreshOnStateChanged(error, refresh);
          applyProblemDetails(form, error);
        }
      }}
    >
      <Field
        variant="number"
        name="basicSalary"
        label={"Monthly basic salary (" + pay.currency + ")"}
        min={0}
        step={0.01}
        control={form.control}
      />
      <Field
        variant="select"
        name="paymentMethod"
        label="Payment method"
        options={options(PaymentMethod)}
        control={form.control}
        required
      />
    </FormDialog>
  );
}
