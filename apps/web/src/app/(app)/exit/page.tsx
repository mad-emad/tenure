import type { Metadata } from "next";
import { MyResignation } from "@/features/exits/components/exit-pages";

export const metadata: Metadata = { title: "My resignation" };

export default function Page() {
  return <MyResignation />;
}
