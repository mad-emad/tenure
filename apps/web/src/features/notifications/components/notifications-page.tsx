"use client";
import { FeedPagination } from "@/components/shared/feed-pagination";

import { BellIcon } from "@solar-icons/react/linear/bell";
import { CheckReadIcon as CheckCheckIcon } from "@solar-icons/react/linear/check-read";
import { parseAsInteger, parseAsString, useQueryStates } from "nuqs";
import { EmptyState } from "@/components/shared/empty-state";
import { ErrorState } from "@/components/shared/error-state";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { CardSkeleton } from "@/components/shared/skeletons";
import { Tabs } from "@/components/shared/url-tabs";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { useListMyNotifications } from "@/lib/api/generated/notifications/notifications";
import { useReadActions } from "../hooks/use-read-actions";
import { NotificationRow } from "./notification-row";

const pageSize = 20;

const parsers = {
  filter: parseAsString.withDefault("all"),
  page: parseAsInteger.withDefault(1),
};

export function NotificationsPage() {
  const { page, unreadOnly, query, markOne, markAll, unreadCount, total, setState } =
    useNotificationsPage();
  return (
    <Page>
      <PageHeader
        title="Notifications"
        actions={
          unreadCount > 0 ? (
            <Button
              type="button"
              variant="outline"
              pending={markAll.isPending}
              onClick={() => markAll.mutate()}
            >
              <CheckCheckIcon aria-hidden />
              Mark all as read
            </Button>
          ) : undefined
        }
      />
      <Tabs
        label="Notification filter"
        value={unreadOnly ? "unread" : "all"}
        onValueChange={(next) =>
          void setState({ filter: next === "all" ? null : next, page: null })
        }
        tabs={[
          { value: "all", label: "All" },
          { value: "unread", label: "Unread", count: unreadCount },
        ]}
      />
      {query.isPending ? (
        <CardSkeleton />
      ) : query.isError ? (
        <ErrorState error={query.error} onRetry={() => void query.refetch()} />
      ) : query.data.items.length === 0 && page === 1 ? (
        <Card>
          <EmptyState
            icon={BellIcon}
            title={
              unreadOnly ? "You have no unread notifications." : "You have no notifications yet."
            }
          />
        </Card>
      ) : (
        <div className="flex flex-col gap-4">
          {/* Rows sit 10 px inside the card with 10 px corners, as in the bell's panel, so a
              hovered row's curve runs parallel to the card's (UI-13). */}
          <Card className="p-2.5">
            <ul className="flex flex-col">
              {query.data.items.map((item) => (
                <li key={item.id}>
                  <NotificationRow
                    item={item}
                    showMarkAction
                    onMarkRead={(id) => markOne.mutateAsync({ id })}
                  />
                </li>
              ))}
            </ul>
          </Card>
          <FeedPagination
            total={total}
            page={page}
            pageSize={pageSize}
            onPageChange={(next) => void setState({ page: next })}
          />
        </div>
      )}
    </Page>
  );
}

function useNotificationsPage() {
  const [state, setState] = useQueryStates(parsers, { history: "push" });
  const unreadOnly = state.filter === "unread";
  const page = Math.max(1, state.page);
  const { markOne, markAll } = useReadActions();

  const query = useListMyNotifications({
    page,
    pageSize,
    unread: unreadOnly ? true : undefined,
  });

  const unreadCount = query.data?.unreadCount ?? 0;
  const total = query.data?.total ?? 0;

  return { page, unreadOnly, query, markOne, markAll, unreadCount, total, setState };
}
