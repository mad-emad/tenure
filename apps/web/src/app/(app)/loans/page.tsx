import type { Metadata } from "next";
import { MyLoansPage } from "@/features/compensation/components/my-loans-page";

export const metadata: Metadata = { title: "My loans" };

export default function LoansPage() {
  return <MyLoansPage />;
}
