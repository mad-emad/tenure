import type { Metadata } from "next";
import { MyPayPage } from "@/features/compensation/components/my-pay-page";

export const metadata: Metadata = { title: "My pay" };

export default function PayPage() {
  return <MyPayPage />;
}
