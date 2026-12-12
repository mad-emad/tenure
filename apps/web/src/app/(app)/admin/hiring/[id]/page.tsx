import type { Metadata } from "next";
import { CandidatePage } from "@/features/hiring/components/candidate-page";
import { PersonFormPage } from "@/features/people/components/person-form-page";

export const metadata: Metadata = { title: "Candidate" };

export default async function Page({ params }: { params: Promise<{ id: string }> }) {
  return <CandidatePage id={(await params).id} hireForm={PersonFormPage} />;
}
