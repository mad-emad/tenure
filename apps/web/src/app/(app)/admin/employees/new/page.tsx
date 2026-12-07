import type { Metadata } from "next";
import { PersonFormPage } from "@/features/people/components/person-form-page";

export const metadata: Metadata = { title: "Add person" };

export default function Page() {
  return <PersonFormPage />;
}
