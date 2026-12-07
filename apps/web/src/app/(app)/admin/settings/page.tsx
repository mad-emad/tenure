import type { Metadata } from "next";
import { OrganizationSettingsPage } from "@/features/organization/components/organization-settings-page";

export const metadata: Metadata = { title: "Organization settings" };

export default function Page() {
  return <OrganizationSettingsPage />;
}
