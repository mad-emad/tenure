import type { Metadata } from "next";
import { MyLeavePage } from "@/features/leave/components/my-leave-page";

export const metadata: Metadata = { title: "My leave" };

export default function RoutePage() {
  return <MyLeavePage />;
}
