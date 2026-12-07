"use client";

import { ChevronLeftIcon, ChevronRightIcon } from "lucide-react";
import { useId } from "react";
import { Button } from "@/components/ui/button";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { pageNumbers, pageSizes, rangeText } from "./table-codecs";
import type { TableState } from "./use-table-state";

// "Showing 26–50 of 153", the page size and previous, numbered and next buttons (UI-40).
export function DataTableFooter({ table, total }: { table: TableState; total: number }) {
  const pageCount = Math.max(1, Math.ceil(total / table.pageSize));
  const labelId = useId();
  return (
    <div data-print="hide" className="flex flex-wrap items-center justify-between gap-4 text-sm">
      <p className="text-muted-foreground tabular-nums">
        {rangeText(table.page, table.pageSize, total)}
      </p>
      <div className="flex flex-wrap items-center gap-4">
        <div className="flex items-center gap-2">
          <span id={labelId} className="text-muted-foreground">
            Rows per page
          </span>
          <Select
            value={String(table.pageSize)}
            onValueChange={(value) => {
              const size = pageSizes.find((candidate) => String(candidate) === value);
              if (size !== undefined) {
                table.setPageSize(size);
              }
            }}
          >
            <SelectTrigger aria-labelledby={labelId} className="h-9 w-auto">
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              {pageSizes.map((size) => (
                <SelectItem key={size} value={String(size)}>
                  {size}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </div>
        <nav aria-label="Pages" className="flex items-center gap-1">
          <Button
            variant="outline"
            size="sm"
            aria-label="Previous page"
            disabled={table.page <= 1}
            onClick={() => table.setPage(Math.min(table.page - 1, pageCount))}
          >
            <ChevronLeftIcon aria-hidden className="rtl:rotate-180" />
          </Button>
          {pageNumbers(table.page, pageCount).map((entry, index) =>
            entry === "gap" ? (
              <span key={`gap-${String(index)}`} aria-hidden className="px-1 text-muted-foreground">
                …
              </span>
            ) : (
              <Button
                key={entry}
                variant={entry === table.page ? "secondary" : "ghost"}
                size="sm"
                aria-current={entry === table.page ? "page" : undefined}
                aria-label={`Page ${String(entry)}`}
                className="hidden tabular-nums sm:inline-flex"
                onClick={() => table.setPage(entry)}
              >
                {entry}
              </Button>
            ),
          )}
          <Button
            variant="outline"
            size="sm"
            aria-label="Next page"
            disabled={table.page >= pageCount}
            onClick={() => table.setPage(table.page + 1)}
          >
            <ChevronRightIcon aria-hidden className="rtl:rotate-180" />
          </Button>
        </nav>
      </div>
    </div>
  );
}
