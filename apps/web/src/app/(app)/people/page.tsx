import type { Metadata } from "next";
import { DirectoryPage } from "@/features/people/components/directory-page";

export const metadata: Metadata = { title: "Directory" };

export default function Page() {
  return <DirectoryPage />;
}
