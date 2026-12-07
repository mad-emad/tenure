import type { Metadata } from "next";
import { PersonDetailPage } from "@/features/people/components/person-detail-page";

export const metadata: Metadata = { title: "Profile" };

export default async function Page({ params }: PageProps<"/people/[id]">) {
  const { id } = await params;
  return <PersonDetailPage id={id} />;
}
