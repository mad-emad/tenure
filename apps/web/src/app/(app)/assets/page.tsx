import type { Metadata } from "next";
import { MyAssetsPage } from "@/features/assets/components/my-assets-page";

export const metadata: Metadata = { title: "My assets" };

export default function AssetsPage() {
  return <MyAssetsPage />;
}
