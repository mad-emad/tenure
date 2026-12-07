import type { Metadata } from "next";
import { CompanyFormPage } from "@/features/organization/components/company-form-page";

export const metadata: Metadata = { title: "Edit company" };

export default async function Page({ params }: PageProps<"/admin/companies/[id]/edit">) {
  const { id } = await params;
  return <CompanyFormPage id={id} />;
}
