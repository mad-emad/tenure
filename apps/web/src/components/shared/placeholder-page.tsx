import { ConstructionIcon } from "lucide-react";
import { EmptyState } from "./empty-state";
import { Page } from "./page";
import { PageHeader } from "./page-header";

// The stand-in body of a route whose module has not been built yet (05-architecture.md WEB-37).
// The owning package replaces the page that renders it.
export function PlaceholderPage({ title }: { title: string }) {
  return (
    <Page>
      <PageHeader title={title} />
      <EmptyState icon={ConstructionIcon} title="This page is not built yet." />
    </Page>
  );
}
