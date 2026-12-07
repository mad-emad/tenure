import type { Metadata } from "next";
import { ShiftFormPage } from "@/features/attendance/components/shift-form-page";

export const metadata: Metadata = { title: "Edit shift" };

export default async function Page({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  return <ShiftFormPage id={id} />;
}
