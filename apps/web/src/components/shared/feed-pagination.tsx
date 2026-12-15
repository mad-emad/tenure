"use client";
import { AltArrowLeftIcon } from "@solar-icons/react/linear/alt-arrow-left";
import { AltArrowRightIcon } from "@solar-icons/react/linear/alt-arrow-right";
import { useEffect } from "react";
import { Button } from "@/components/ui/button";

/** The last page of a feed; an empty feed has one, empty, page. */
export function lastPageOf(total: number, pageSize: number): number {
  return Math.max(1, Math.ceil(total / pageSize));
}

// The pager under a paged feed. When the current page is past the last one (its last items were
// read, removed or deleted), it moves the feed back to the last page, so the feed shows items or
// its empty state rather than a blank card (UI-44).
export function FeedPagination({
  page,
  pageSize,
  total,
  onPageChange,
}: {
  page: number;
  pageSize: number;
  total: number;
  onPageChange: (page: number) => void;
}) {
  const totalPages = lastPageOf(total, pageSize);
  useEffect(() => {
    if (page > totalPages) onPageChange(totalPages);
  }, [page, totalPages, onPageChange]);
  if (totalPages === 1 && page === 1) return null;
  return (
    <nav
      aria-label="Pagination"
      className="flex flex-wrap items-center justify-between gap-2 text-sm text-muted-foreground"
    >
      <span className="tabular-nums">
        Page {page} of {totalPages} ({total} total)
      </span>
      <div className="flex items-center gap-2">
        <Button
          type="button"
          variant="outline"
          disabled={page <= 1}
          onClick={() => onPageChange(page - 1)}
        >
          <AltArrowLeftIcon aria-hidden className="rtl:rotate-180" />
          Previous
        </Button>
        <Button
          type="button"
          variant="outline"
          disabled={page >= totalPages}
          onClick={() => onPageChange(page + 1)}
        >
          Next
          <AltArrowRightIcon aria-hidden className="rtl:rotate-180" />
        </Button>
      </div>
    </nav>
  );
}
