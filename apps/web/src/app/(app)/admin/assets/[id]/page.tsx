import type { Metadata } from "next";
import { AssetDetailPage } from "@/features/assets/components/asset-detail-page";

export const metadata: Metadata = { title: "Asset" };

export default async function AdminAssetsDetailPage({
  params,
}: {
  params: Promise<{ id: string }>;
}) {
  const { id } = await params;
  return <AssetDetailPage id={id} />;
}
