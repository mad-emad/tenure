import type { Metadata } from "next";
import { CompanyDetailPage } from "@/features/organization/components/company-detail-page";

export const metadata: Metadata = { title: "Company" };

export default async function Page({ params }: PageProps<"/admin/companies/[id]">) {
  const { id } = await params;
  return <CompanyDetailPage id={id} />;
}
