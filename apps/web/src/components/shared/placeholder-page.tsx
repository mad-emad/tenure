import { ConstructionIcon } from "lucide-react";
import { EmptyState } from "./empty-state";
import { Page } from "./page";
import { PageHeader } from "./page-header";
import { RouteTabs } from "./route-tabs";

// The stand-in body of a route whose module has not been built yet (05-architecture.md WEB-37).
// The owning package replaces the page that renders it. The tabs of its navigation entry show, so
// sibling pages stay one click apart.
export function PlaceholderPage({ title }: { title: string }) {
  return (
    <Page>
      <PageHeader title={title} tabs={<RouteTabs />} />
      <EmptyState icon={ConstructionIcon} title="This page is not built yet." />
    </Page>
  );
}
