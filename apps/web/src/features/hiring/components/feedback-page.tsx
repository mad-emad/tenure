"use client";
import { ChatRoundLineIcon } from "@solar-icons/react/linear/chat-round-line";
import { debounce, parseAsInteger, parseAsString, useQueryStates } from "nuqs";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { EmptyState } from "@/components/shared/empty-state";
import { ErrorState } from "@/components/shared/error-state";
import { CardSkeleton } from "@/components/shared/skeletons";
import { FeedPagination } from "@/components/shared/feed-pagination";
import { FilterBar, FilterFrame, SelectFilter } from "@/components/shared/data-table/select-filter";
import { SearchInput } from "@/components/ui/input";
import { useListMyFeedbackRequests } from "@/lib/api/generated/hiring/hiring";
import { CandidateTaskStatus } from "@/lib/api/generated/model";
import { options } from "../schemas";
import { TaskCard } from "./candidate-tasks";
const parsers = {
  q: parseAsString.withDefault(""),
  page: parseAsInteger.withDefault(1),
  status: parseAsString.withDefault(""),
};
export function FeedbackPage() {
  const [state, setState] = useQueryStates(parsers);
  const status = Object.values(CandidateTaskStatus).find((value) => value === state.status);
  const page = Math.max(1, state.page);
  const query = useListMyFeedbackRequests({
    page,
    pageSize: 20,
    status,
    q: state.q.trim() || undefined,
  });
  return (
    <Page>
      <PageHeader title="Feedback requests" />
      <FilterBar>
        <FilterFrame label="Search feedback requests">
          {(control) => (
            <SearchInput
              {...control}
              placeholder="Task, candidate or job"
              value={state.q}
              onChange={(event) =>
                void setState(
                  { q: event.target.value || null, page: null },
                  { history: "replace", limitUrlUpdates: debounce(300) },
                )
              }
            />
          )}
        </FilterFrame>
        <SelectFilter
          label="Task status"
          value={status ?? null}
          allLabel="All statuses"
          options={options(CandidateTaskStatus)}
          onChange={(next) => void setState({ status: next, page: null })}
        />
      </FilterBar>
      {query.isPending ? (
        <CardSkeleton />
      ) : query.isError ? (
        <ErrorState error={query.error} onRetry={() => void query.refetch()} />
      ) : (
        <>
          {query.data.total === 0 ? (
            state.q.trim() !== "" || status !== undefined ? (
              <EmptyState
                variant="no-results"
                title="No feedback requests match these filters."
                onClearFilters={() => void setState({ q: null, status: null, page: null })}
              />
            ) : (
              <EmptyState icon={ChatRoundLineIcon} title="No one has asked you for feedback yet." />
            )
          ) : null}
          {query.data.items.map((task) => (
            <TaskCard key={task.id} task={task} />
          ))}
          <FeedPagination
            page={page}
            pageSize={20}
            total={query.data.total}
            onPageChange={(next) => void setState({ page: next })}
          />
        </>
      )}
    </Page>
  );
}
