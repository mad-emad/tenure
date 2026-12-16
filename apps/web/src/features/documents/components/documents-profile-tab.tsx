"use client";
import { DocumentTextIcon } from "@solar-icons/react/linear/document-text";
import { EmptyState } from "@/components/shared/empty-state";
import { ErrorState } from "@/components/shared/error-state";
import { FigureStrip } from "@/components/shared/figure-strip";
import { CardSkeleton } from "@/components/shared/skeletons";
import { Card } from "@/components/ui/card";
import {
  useListDocumentTypeOptions,
  useListMyDocuments,
} from "@/lib/api/generated/documents/documents";
import type { ListMyDocumentsItem } from "@/lib/api/generated/model";
import { TypeCard } from "./document-type-card";
import type { Owner } from "./upload-dialog";

// Where the person's documents stand, counted from the same list the cards are drawn from. Only
// the states that hold something are shown, and only when there are at least two to compare: one
// figure alone says nothing the cards under it do not.
function Standing({ items }: { items: ListMyDocumentsItem[] }) {
  const count = (test: (item: ListMyDocumentsItem) => boolean) => items.filter(test).length;
  const figures = [
    { label: "Required", value: count((item) => item.state === "missing" && item.required) },
    { label: "Waiting for verification", value: count((item) => item.state === "waiting") },
    { label: "Verified", value: count((item) => item.state === "verified") },
    { label: "Expiring within 30 days", value: count((item) => item.expiry === "expiring") },
  ].filter((figure) => figure.value > 0);
  return figures.length < 2 ? null : <FigureStrip label="Documents by state" figures={figures} />;
}

// What needs the person comes first: a required type with nothing uploaded, then one waiting for
// verification, then the optional ones, then what is already verified. The list's own order holds
// inside each group.
function rank(item: ListMyDocumentsItem) {
  if (item.state === "missing") {
    return item.required ? 0 : 2;
  }
  return item.state === "waiting" ? 1 : 3;
}

export function DocumentsProfileTab({ employeeId }: Owner) {
  const query = useListMyDocuments(employeeId ? { employeeId } : undefined);
  const types = useListDocumentTypeOptions();
  if (query.isPending || types.isPending) return <CardSkeleton />;
  if (query.isError || types.isError)
    return (
      <ErrorState
        error={query.error ?? types.error}
        onRetry={() => {
          void query.refetch();
          void types.refetch();
        }}
      />
    );
  if (!query.data.length)
    return (
      <Card>
        <EmptyState icon={DocumentTextIcon} title="No document types have been added yet." />
      </Card>
    );
  const byId = new Map(types.data.map((type) => [type.id, type]));
  const items = query.data.toSorted((first, second) => rank(first) - rank(second));
  return (
    <div className="flex flex-col gap-4">
      <Standing items={query.data} />
      <div className="grid items-start gap-4 lg:grid-cols-2">
        {items.map((item) => (
          <TypeCard
            key={item.documentTypeId}
            employeeId={employeeId}
            item={item}
            type={byId.get(item.documentTypeId)}
          />
        ))}
      </div>
    </div>
  );
}
