"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useRouter } from "next/navigation";
import { useForm } from "react-hook-form";
import { Combobox } from "@/components/shared/combobox";
import { DateField } from "@/components/shared/date-fields";
import { useDiscardChanges } from "@/components/shared/discard-changes";
import { ErrorState } from "@/components/shared/error-state";
import { Field, FormError, FormSection } from "@/components/shared/field";
import { FormActions } from "@/components/shared/form-actions";
import { notify } from "@/components/shared/notify";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { CardSkeleton } from "@/components/shared/skeletons";
import type { CompanyResponse } from "@/lib/api/generated/model";
import {
  useCreateCompany,
  useGetCompany,
  useListCompanyOptions,
  useUpdateCompany,
} from "@/lib/api/generated/organization/organization";
import { applyProblemDetails } from "@/lib/api/problem";
import { routes } from "@/lib/routes";
import { useSession } from "@/lib/session/session-provider";
import { useInvalidateCompanies } from "../hooks/use-invalidate-companies";
import { type CompanyFormValues, companySchema, todayIn } from "../schemas";

const textFields = [
  ["legalName", "Legal name"],
  ["registrationNumber", "Identification number"],
] as const;
const businessFields = [
  ["businessType", "Type of business"],
  ["sector", "Sector"],
  ["businessDescription", "Nature of business"],
] as const;
const addressFields = [
  ["country", "Country"],
  ["region", "State or region"],
  ["city", "City"],
  ["address", "Address"],
  ["postalCode", "Postal code"],
] as const;

type TextName =
  | (typeof textFields)[number][0]
  | (typeof businessFields)[number][0]
  | (typeof addressFields)[number][0];

const blank: CompanyFormValues = {
  name: "",
  legalName: "",
  registrationNumber: "",
  parentCompanyId: null,
  establishedOn: null,
  businessType: "",
  sector: "",
  businessDescription: "",
  country: "",
  region: "",
  city: "",
  address: "",
  postalCode: "",
};

function valuesOf(company: CompanyResponse | null): CompanyFormValues {
  if (company === null) {
    return blank;
  }
  return {
    name: company.name,
    legalName: company.legalName,
    registrationNumber: company.registrationNumber,
    parentCompanyId: company.parentCompany?.id ?? null,
    establishedOn: company.establishedOn,
    businessType: company.businessType,
    sector: company.sector,
    businessDescription: company.businessDescription,
    country: company.country,
    region: company.region,
    city: company.city,
    address: company.address,
    postalCode: company.postalCode,
  };
}

function CompanyForm({ company }: { company: CompanyResponse | null }) {
  const router = useRouter();
  const { organization } = useSession();
  const today = todayIn(organization.timeZone);
  const invalidate = useInvalidateCompanies(company?.id);
  const create = useCreateCompany({ mutation: { onSuccess: invalidate } });
  const update = useUpdateCompany({ mutation: { onSuccess: invalidate } });
  const options = useListCompanyOptions();
  const back = company === null ? routes.admin.companies : routes.admin.company(company.id);
  const form = useForm<CompanyFormValues>({
    resolver: zodResolver(companySchema(today)),
    defaultValues: valuesOf(company),
  });
  const discard = useDiscardChanges(form.formState.isDirty, () => router.push(back));
  // A company cannot be its own parent (ORG-11); the API refuses a longer loop.
  const parents = (options.data ?? [])
    .filter((c) => c.id !== company?.id)
    .map((c) => ({ value: c.id, label: c.name }));

  async function submit(values: CompanyFormValues) {
    try {
      const saved =
        company === null
          ? await create.mutateAsync({ data: values })
          : await update.mutateAsync({ id: company.id, data: values });
      notify.success(company === null ? "Company added." : "Company saved.");
      router.push(routes.admin.company(saved.id));
    } catch (error) {
      // common.conflict names "name" and invalid_reference its field; a loop names none.
      applyProblemDetails(form, error, { "organization.hierarchy_cycle": "parentCompanyId" });
    }
  }

  const text = ([name, label]: readonly [TextName, string]) => (
    <Field key={name} variant="text" control={form.control} name={name} label={label} />
  );

  return (
    <form
      noValidate
      className="flex flex-col gap-8"
      onSubmit={(event) => void form.handleSubmit(submit)(event)}
    >
      <FormSection title="Company">
        <Field variant="text" control={form.control} name="name" label="Name" required />
        {textFields.map(text)}
        <Field
          variant="custom"
          control={form.control}
          name="parentCompanyId"
          label="Parent company"
          render={(field, control) => (
            <Combobox
              {...control}
              placeholder="No parent company"
              options={parents}
              loading={options.isPending}
              value={field.value}
              onChange={field.onChange}
            />
          )}
        />
        <DateField
          control={form.control}
          name="establishedOn"
          label="Date of establishment"
          max={today}
        />
      </FormSection>
      <FormSection title="Business">{businessFields.map(text)}</FormSection>
      <FormSection title="Address">{addressFields.map(text)}</FormSection>
      {/* A refusal that names no field, such as a hierarchy loop (WEB-26). */}
      <FormError message={form.formState.errors.root?.["server"]?.message} />
      <FormActions
        submitLabel={company === null ? "Add company" : "Save"}
        pending={form.formState.isSubmitting}
        onCancel={discard.cancel}
      />
      {discard.dialog}
    </form>
  );
}

// Adds a company, or edits one when `id` is given: a long form on its own page (UI-45, ORG-10).
export function CompanyFormPage({ id }: { id?: string }) {
  const company = useGetCompany(id ?? "", { query: { enabled: id !== undefined } });
  const title = id === undefined ? "Add company" : "Edit company";

  if (id === undefined) {
    return (
      <Page>
        <PageHeader title={title} />
        <CompanyForm company={null} />
      </Page>
    );
  }

  return (
    <Page>
      <PageHeader title={company.data === undefined ? title : `Edit ${company.data.name}`} />
      {company.isPending ? (
        <CardSkeleton />
      ) : company.isError ? (
        <ErrorState variant="page" error={company.error} onRetry={() => void company.refetch()} />
      ) : (
        <CompanyForm company={company.data} />
      )}
    </Page>
  );
}
