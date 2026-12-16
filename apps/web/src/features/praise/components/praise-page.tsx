"use client";

import { HandStarsIcon } from "@solar-icons/react/linear/hand-stars";
import { MedalRibbonIcon } from "@solar-icons/react/linear/medal-ribbon";
import { debounce, parseAsInteger, parseAsString, useQueryStates } from "nuqs";
import { useState } from "react";
import { FilterBar, FilterFrame, SelectFilter } from "@/components/shared/data-table/select-filter";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { SectionCard } from "@/components/shared/section-card";
import { Button } from "@/components/ui/button";
import { focusRing } from "@/components/ui/focus";
import { SearchInput } from "@/components/ui/input";
import { PraiseBadge } from "@/lib/api/generated/model";
import { cn } from "@/lib/utils";
import { praiseBadgeOptions } from "../badges";
import { BadgeMedal } from "./badge-medal";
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

// The nine badges beside the feed from `xl`, each with its medal: the list shows what praise
// can be given for, and a press narrows the feed to one badge (a second press shows all again).
function BadgeRail({
  value,
  onChange,
}: {
  value: PraiseBadge | undefined;
  onChange: (badge: string | null) => void;
}) {
  return (
    <SectionCard title="Badges" icon={MedalRibbonIcon} className="sticky top-8">
      <ul aria-label="Filter by badge" className="-m-2 flex flex-col gap-1">
        {praiseBadgeOptions.map((option) => (
          <li key={option.value}>
            <button
              type="button"
              aria-pressed={value === option.value}
              className={cn(
                focusRing,
                "flex w-full items-center gap-3 rounded-md p-2 text-start text-sm font-medium transition-colors duration-150 ease-out hover:bg-accent aria-pressed:bg-accent",
              )}
              onClick={() => onChange(value === option.value ? null : option.value)}
            >
              <BadgeMedal badge={option.value} size={32} />
              {option.label}
            </button>
          </li>
        ))}
      </ul>
    </SectionCard>
  );
}

export function PraisePage() {
  const [state, setState] = useQueryStates(parsers);
  const [creating, setCreating] = useState(false);
  const badge = asBadge(state.badge);
  const page = Math.max(1, state.page);
  const chooseBadge = (next: string | null) =>
    void setState({ badge: next, page: null }, { history: "push" });

  return (
    <Page>
      <PageHeader
        title="Praise"
        description="Public recognition shared across the organization."
        actions={
          <Button type="button" onClick={() => setCreating(true)}>
            <HandStarsIcon aria-hidden />
            Give praise
          </Button>
        }
      />
      <div className="grid grid-cols-1 gap-4 xl:grid-cols-3">
        <div className="flex min-w-0 flex-col gap-4 xl:col-span-2">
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
            {/* From `xl` the rail's list of badges is the filter, so the select steps aside. */}
            <div className="xl:hidden">
              <SelectFilter
                label="Badge"
                value={badge ?? null}
                onChange={chooseBadge}
                options={praiseBadgeOptions}
                allLabel="All badges"
              />
            </div>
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
        </div>
        <aside className="hidden min-w-0 xl:block">
          <BadgeRail value={badge} onChange={chooseBadge} />
        </aside>
      </div>
      <PraiseFormDialog open={creating} onOpenChange={setCreating} />
    </Page>
  );
}
