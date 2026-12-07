import type { Metadata } from "next";
import { ShiftFormPage } from "@/features/attendance/components/shift-form-page";

export const metadata: Metadata = { title: "Add shift" };

export default function Page() {
  return <ShiftFormPage />;
}
