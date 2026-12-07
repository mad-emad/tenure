import type { Metadata } from "next";
import { CompanyFormPage } from "@/features/organization/components/company-form-page";

export const metadata: Metadata = { title: "Add company" };

export default function Page() {
  return <CompanyFormPage />;
}
