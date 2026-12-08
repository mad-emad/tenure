import type { Metadata } from "next";
import { AssetCategoriesPage } from "@/features/assets/components/asset-categories-page";

export const metadata: Metadata = { title: "Asset categories" };

export default function AdminAssetsCategoriesPage() {
  return <AssetCategoriesPage />;
}
