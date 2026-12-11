"use client";

import { PlusIcon, SearchIcon } from "lucide-react";
import { debounce, parseAsInteger, parseAsString, useQueryStates } from "nuqs";
import { useState } from "react";
import { SelectFilter } from "@/components/shared/data-table/select-filter";
import { FieldFrame } from "@/components/shared/field-frame";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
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
            <PlusIcon aria-hidden />
            Give praise
          </Button>
        }
      />
      <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
        <FieldFrame label="Search praise">
          {(control) => (
            <div className="relative">
              <SearchIcon
                aria-hidden
                className="pointer-events-none absolute start-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground"
              />
              <Input
                {...control}
                type="search"
                className="ps-9"
                placeholder="Search by person or message"
                value={state.q}
                onChange={(event) =>
                  void setState(
                    { q: event.target.value || null, page: null },
                    { history: "replace", limitUrlUpdates: debounce(300) },
                  )
                }
              />
            </div>
          )}
        </FieldFrame>
        <SelectFilter
          label="Badge"
          value={badge ?? null}
          onChange={(next) => void setState({ badge: next, page: null }, { history: "push" })}
          options={praiseBadgeOptions}
          allLabel="All badges"
        />
      </div>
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
