import type { Metadata } from "next";
import { notFound } from "next/navigation";
import { isProduction } from "@/lib/env";
import { ComponentGallery } from "./component-gallery";

export const metadata: Metadata = { title: "Components", robots: { index: false } };

// The component gallery of 10-interface.md, for development only (05-architecture.md WEB-01).
export default function ComponentsPage() {
  if (isProduction) {
    notFound();
  }
  return <ComponentGallery />;
}
