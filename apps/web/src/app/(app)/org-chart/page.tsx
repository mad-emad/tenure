import type { Metadata } from "next";
import { OrgChartPage } from "@/features/organization/components/org-chart-page";

export const metadata: Metadata = { title: "Org chart" };

export default function Page() {
  return <OrgChartPage />;
}
