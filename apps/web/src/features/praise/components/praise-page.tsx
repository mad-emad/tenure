"use client";

import { AddIcon } from "@solar-icons/react/linear/add";
import { debounce, parseAsInteger, parseAsString, useQueryStates } from "nuqs";
import { useState } from "react";
import { FilterBar, FilterFrame, SelectFilter } from "@/components/shared/data-table/select-filter";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { Button } from "@/components/ui/button";
import { SearchInput } from "@/components/ui/input";
import { PraiseBadge } from "@/lib/api/generated/model";
import { praiseBadgeOptions } from "../badges";
import { PraiseFeed } from "./praise-feed";
import { PraiseFormDialog } from "./praise-form-dialog";

const parsers = {
  page: parseAsInteger.withDefault(1),
  q: parseAsString.withDefault(""),
  badge: parseAsString.withDefault(""),
};

function asBadge(value: string): PraiseBadge | undefined {
  return Object.values(PraiseBadge).find((badge) => badge === value);
}

export function PraisePage() {
  const [state, setState] = useQueryStates(parsers);
  const [creating, setCreating] = useState(false);
  const badge = asBadge(state.badge);
  const page = Math.max(1, state.page);

  return (
    <Page>
      <PageHeader
        title="Praise"
        description="Public recognition shared across the organization."
        actions={
          <Button type="button" onClick={() => setCreating(true)}>
            <AddIcon aria-hidden />
            Give praise
          </Button>
        }
      />
      <FilterBar>
        <FilterFrame label="Search praise">
          {(control) => (
            <SearchInput
              {...control}
              placeholder="Person or message"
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
          label="Badge"
          value={badge ?? null}
          onChange={(next) => void setState({ badge: next, page: null }, { history: "push" })}
          options={praiseBadgeOptions}
          allLabel="All badges"
        />
      </FilterBar>
      <PraiseFeed
        badge={badge}
        q={state.q}
        page={page}
        onPageChange={(next) => void setState({ page: next }, { history: "push" })}
        onClearFilters={() =>
          void setState({ q: null, badge: null, page: null }, { history: "push" })
        }
        onGivePraise={() => setCreating(true)}
      />
      <PraiseFormDialog open={creating} onOpenChange={setCreating} />
    </Page>
  );
}
