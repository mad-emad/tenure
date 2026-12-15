"use client";

import { TrashBinTrashIcon } from "@solar-icons/react/linear/trash-bin-trash";
import { PenIcon } from "@solar-icons/react/linear/pen";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { type ReactNode, useState } from "react";
import { ErrorState } from "@/components/shared/error-state";
import { DateText } from "@/components/shared/format";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { CardSkeleton } from "@/components/shared/skeletons";
import { Button } from "@/components/ui/button";
import { PageSection, SectionCard } from "@/components/shared/section-card";
import type { CompanyResponse } from "@/lib/api/generated/model";
import {
  useGetCompany,
  useRemoveCompanyLogo,
  useReplaceCompanyLogo,
} from "@/lib/api/generated/organization/organization";
import { routes } from "@/lib/routes";
import { linkClasses } from "@/components/ui/focus";
import { useInvalidateCompanies } from "../hooks/use-invalidate-companies";
import { CompanyComments } from "./company-comments";
import { DeleteCompanyDialog } from "./delete-company-dialog";
import { ImageControl } from "./image-control";

function Details({ title, rows }: { title: string; rows: [string, ReactNode][] }) {
  return (
    <SectionCard title={title}>
      <dl className="grid gap-x-6 gap-y-3 sm:grid-cols-2">
        {rows.map(([label, value]) => (
          <div key={label} className="flex min-w-0 flex-col gap-1">
            <dt className="text-xs text-muted-foreground">{label}</dt>
            <dd className="text-sm break-words">{value === "" || value === null ? "—" : value}</dd>
          </div>
        ))}
      </dl>
    </SectionCard>
  );
}

function CompanyDetails({ company }: { company: CompanyResponse }) {
  const invalidate = useInvalidateCompanies(company.id);
  const replace = useReplaceCompanyLogo({ mutation: { onSuccess: invalidate } });
  const remove = useRemoveCompanyLogo({ mutation: { onSuccess: invalidate } });
  const parent = company.parentCompany;

  return (
    <div className="grid gap-4 lg:grid-cols-3">
      <div className="flex flex-col gap-4 lg:col-span-2">
        <Details
          title="Company"
          rows={[
            ["Legal name", company.legalName],
            ["Identification number", company.registrationNumber],
            [
              "Parent company",
              parent === null ? (
                ""
              ) : (
                <Link href={routes.admin.company(parent.id)} className={linkClasses}>
                  {parent.name}
                </Link>
              ),
            ],
            [
              "Date of establishment",
              company.establishedOn === null ? "" : <DateText value={company.establishedOn} />,
            ],
            ["People", String(company.peopleCount)],
          ]}
        />
        <Details
          title="Business"
          rows={[
            ["Type of business", company.businessType],
            ["Sector", company.sector],
            ["Nature of business", company.businessDescription],
          ]}
        />
        <Details
          title="Address"
          rows={[
            ["Country", company.country],
            ["State or region", company.region],
            ["City", company.city],
            ["Address", company.address],
            ["Postal code", company.postalCode],
          ]}
        />
      </div>
      <SectionCard title="Logo" className="self-start">
        <ImageControl
          label="Logo"
          url={company.logoUrl}
          onUpload={(file) => replace.mutateAsync({ id: company.id, data: { file } })}
          onRemove={() => remove.mutateAsync({ id: company.id })}
        />
      </SectionCard>
    </div>
  );
}

// One company's full record, Admin-only (ORG-14), with Admins' comments on it (ORG-15).
export function CompanyDetailPage({ id }: { id: string }) {
  const router = useRouter();
  const company = useGetCompany(id);
  const [deleting, setDeleting] = useState(false);

  return (
    <Page>
      <PageHeader
        title={company.data?.name ?? "Company"}
        actions={
          company.data === undefined ? undefined : (
            <>
              <Button variant="outline" onClick={() => setDeleting(true)}>
                <TrashBinTrashIcon aria-hidden />
                Delete
              </Button>
              <Button asChild>
                <Link href={routes.admin.companyEdit(id)}>
                  <PenIcon aria-hidden />
                  Edit
                </Link>
              </Button>
            </>
          )
        }
      />
      {company.isPending ? (
        <CardSkeleton />
      ) : company.isError ? (
        <ErrorState variant="page" error={company.error} onRetry={() => void company.refetch()} />
      ) : (
        <div className="flex flex-col gap-6">
          <CompanyDetails company={company.data} />
          <PageSection title="Comments">
            <CompanyComments companyId={id} />
          </PageSection>
        </div>
      )}
      {deleting && company.data !== undefined && (
        <DeleteCompanyDialog
          company={company.data}
          onClose={() => setDeleting(false)}
          onDeleted={() => router.push(routes.admin.companies)}
        />
      )}
    </Page>
  );
}
