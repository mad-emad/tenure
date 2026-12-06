import { Card } from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";

const rows = ["r1", "r2", "r3", "r4", "r5"] as const;

// Loading placeholders shaped like the content (UI-42, WEB-40).
export function TableSkeleton({ columns }: { columns: string[] }) {
  return (
    <div aria-busy="true">
      <span className="sr-only">Loading</span>
      <Table>
        <TableHeader>
          <TableRow>
            {columns.map((column) => (
              <TableHead key={column}>{column}</TableHead>
            ))}
          </TableRow>
        </TableHeader>
        <TableBody>
          {rows.map((row) => (
            <TableRow key={row}>
              {columns.map((column) => (
                <TableCell key={column}>
                  <Skeleton className="h-4 w-full max-w-40" />
                </TableCell>
              ))}
            </TableRow>
          ))}
        </TableBody>
      </Table>
    </div>
  );
}

export function CardSkeleton() {
  return (
    <Card aria-busy="true" className="gap-4 p-4 md:p-6">
      <span className="sr-only">Loading</span>
      <Skeleton className="h-4 w-1/3" />
      <Skeleton className="h-8 w-1/2" />
      <Skeleton className="h-4 w-2/3" />
    </Card>
  );
}

export function PageSkeleton() {
  return (
    <div
      aria-busy="true"
      className="mx-auto flex w-full max-w-6xl flex-col gap-6 px-4 pb-4 md:px-6 md:pb-6"
    >
      <span className="sr-only">Loading</span>
      <Skeleton className="mt-0.5 mb-2 h-12 w-56 rounded-sm" />
      <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-3">
        <CardSkeleton />
        <CardSkeleton />
        <CardSkeleton />
      </div>
    </div>
  );
}
