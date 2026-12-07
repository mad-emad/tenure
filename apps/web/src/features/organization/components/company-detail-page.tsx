"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { type ReactNode, useState } from "react";
import { ErrorState } from "@/components/shared/error-state";
import { DateText } from "@/components/shared/format";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { CardSkeleton } from "@/components/shared/skeletons";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import type { CompanyResponse } from "@/lib/api/generated/model";
import {
  useGetCompany,
  useRemoveCompanyLogo,
  useReplaceCompanyLogo,
} from "@/lib/api/generated/organization/organization";
import { routes } from "@/lib/routes";
import { useInvalidateCompanies } from "../hooks/use-invalidate-companies";
import { CompanyComments } from "./company-comments";
import { DeleteCompanyDialog } from "./delete-company-dialog";
import { ImageControl } from "./image-control";

function Details({ title, rows }: { title: string; rows: [string, ReactNode][] }) {
  return (
    <Card>
      <CardHeader>
        <CardTitle>{title}</CardTitle>
      </CardHeader>
      <CardContent>
        <dl className="grid gap-x-6 gap-y-3 sm:grid-cols-2">
          {rows.map(([label, value]) => (
            <div key={label} className="flex min-w-0 flex-col gap-1">
              <dt className="text-xs text-muted-foreground">{label}</dt>
              <dd className="text-sm break-words">
                {value === "" || value === null ? "—" : value}
              </dd>
            </div>
          ))}
        </dl>
      </CardContent>
    </Card>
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
                <Link
                  href={routes.admin.company(parent.id)}
                  className="underline-offset-4 hover:underline"
                >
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
      <Card className="self-start">
        <CardHeader>
          <CardTitle>Logo</CardTitle>
        </CardHeader>
        <CardContent>
          <ImageControl
            label="Logo"
            url={company.logoUrl}
            onUpload={(file) => replace.mutateAsync({ id: company.id, data: { file } })}
            onRemove={() => remove.mutateAsync({ id: company.id })}
          />
        </CardContent>
      </Card>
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
                Delete
              </Button>
              <Button asChild>
                <Link href={routes.admin.companyEdit(id)}>Edit</Link>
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
          <div className="flex flex-col gap-4">
            <h2 className="text-lg font-semibold">Comments</h2>
            <CompanyComments companyId={id} />
          </div>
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
