"use client";

import { withDepartment } from "../schemas";
import { zodResolver } from "@hookform/resolvers/zod";
import { useForm } from "react-hook-form";
import { useRouter } from "next/navigation";
import { Field } from "@/components/shared/field";
import { FormDialog } from "@/components/shared/form-dialog";
import { useListDepartmentOptions } from "@/lib/api/generated/organization/organization";
import { useCreateCandidate, useUpdateCandidate } from "@/lib/api/generated/hiring/hiring";
import type { CandidateDetailResponse } from "@/lib/api/generated/model";
import { applyProblemDetails, refreshOnStateChanged } from "@/lib/api/problem";
import { routes } from "@/lib/routes";
import { candidateSchema } from "../schemas";
import { useInvalidateHiring } from "../hooks/use-invalidate-hiring";

export function CandidateForm({
  candidate,
  close,
}: {
  candidate?: CandidateDetailResponse;
  close: () => void;
}) {
  const router = useRouter();
  const departments = useListDepartmentOptions();
  const create = useCreateCandidate(),
    update = useUpdateCandidate();
  const refresh = useInvalidateHiring(candidate?.id ?? "");
  const form = useForm({
    resolver: zodResolver(candidateSchema),
    defaultValues: defaults(candidate),
  });
  return (
    <FormDialog
      open
      onOpenChange={(open) => {
        if (!open) close();
      }}
      title={candidate ? "Edit candidate" : "Add candidate"}
      form={form}
      submitLabel={candidate ? "Save changes" : "Add candidate"}
      onSubmit={async (values) => {
        const data = withDepartment(values);
        try {
          const saved = candidate
            ? await update.mutateAsync({ id: candidate.id, data })
            : await create.mutateAsync({ data });
          await refresh();
          close();
          if (!candidate) router.push(routes.admin.candidate(saved.id));
        } catch (error) {
          refreshOnStateChanged(error, refresh);
          applyProblemDetails(form, error);
        }
      }}
    >
      <Field variant="text" name="name" label="Full name" required control={form.control} />
      <Field
        variant="text"
        type="email"
        name="email"
        label="Email"
        required
        control={form.control}
      />
      <Field variant="text" type="tel" name="phone" label="Mobile number" control={form.control} />
      <Field
        variant="text"
        name="jobTitle"
        label="Intended job title"
        required
        control={form.control}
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
    </FormDialog>
  );
}

function defaults(candidate?: CandidateDetailResponse) {
  return {
    name: candidate?.name ?? "",
    email: candidate?.email ?? "",
    phone: candidate?.phone ?? "",
    jobTitle: candidate?.jobTitle ?? "",
    departmentId: candidate?.department?.id ?? "none",
  };
}
