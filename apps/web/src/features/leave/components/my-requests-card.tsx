"use client";

import { InboxIcon } from "@solar-icons/react/linear/inbox";
import { Sun2Icon } from "@solar-icons/react/linear/sun-2";
import { keepPreviousData } from "@tanstack/react-query";
import Link from "next/link";
import { useState } from "react";
import { EmptyState } from "@/components/shared/empty-state";
import { FeedPagination } from "@/components/shared/feed-pagination";
import { DateText, Duration } from "@/components/shared/format";
import { CardNote, QuerySection } from "@/components/shared/section-card";
import { StatusBadge } from "@/components/shared/status-badge";
import { useListMyLeaveRequests } from "@/lib/api/generated/leave/leave";
import { formatCount } from "@/lib/format";
import { routes } from "@/lib/routes";

/** As many rows as stand beside the balance cards without outgrowing them. */
const pageSize = 4;

// The person's requests, newest first (LEAVE-80), as the rows My corrections uses on My
// attendance. Pointing at one, or reaching it with the keyboard, picks its days out of the year.
export function MyRequestsCard({ onHighlight }: { onHighlight: (id: string | null) => void }) {
  const [page, setPage] = useState(1);
  const requests = useListMyLeaveRequests(
    { page, pageSize, sort: "-createdAt" },
    { query: { placeholderData: keepPreviousData } },
  );
  const total = requests.data?.total ?? 0;
  return (
    <QuerySection
      title="My requests"
      icon={InboxIcon}
      action={
        total === 0 ? undefined : <CardNote>{formatCount(total, "request", "requests")}</CardNote>
      }
      query={requests}
    >
      {(data) =>
        data.items.length === 0 ? (
          <EmptyState icon={Sun2Icon} title="No leave requests yet." />
        ) : (
          <>
            <ul className="-m-2 divide-y">
              {data.items.map((request) => (
                <li key={request.id}>
                  <Link
                    href={routes.leaveRequest(request.id)}
                    className="flex items-center justify-between gap-3 rounded-md p-2 outline-none hover:bg-accent focus-visible:ring-2 focus-visible:ring-ring"
                    onPointerEnter={() => onHighlight(request.id)}
                    onPointerLeave={() => onHighlight(null)}
                    onFocus={() => onHighlight(request.id)}
                    onBlur={() => onHighlight(null)}
                  >
                    <span className="flex min-w-0 flex-col">
                      <span className="font-medium">
                        <DateText value={request.startDate} end={request.endDate} show="range" />
                      </span>
                      <span className="truncate text-sm text-muted-foreground">
                        {request.policy.name} · <Duration days={request.days} />
                      </span>
                    </span>
                    <StatusBadge status={request.status} />
                  </Link>
                </li>
              ))}
            </ul>
            <FeedPagination page={page} pageSize={pageSize} total={total} onPageChange={setPage} />
          </>
        )
      }
    </QuerySection>
  );
}
