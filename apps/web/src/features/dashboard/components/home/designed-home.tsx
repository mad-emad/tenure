"use client";

import type { ComponentType } from "react";
import { ErrorState } from "@/components/shared/error-state";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { Skeleton } from "@/components/ui/skeleton";
import type { HomeDesignId } from "../../home-model";
import { BriefHome } from "./brief-home";
import { CompanyHome } from "./company-home";
import { DaybreakHome } from "./daybreak-home";
import { type CheckInButton, type HomeDesignProps, useHomeData } from "./home-data";
import { MosaicHome } from "./mosaic-home";
import { WeekHome } from "./week-home";

const designs: Record<Exclude<HomeDesignId, "current">, ComponentType<HomeDesignProps>> = {
  "1": DaybreakHome,
  "2": MosaicHome,
  "3": BriefHome,
  "4": WeekHome,
  "5": CompanyHome,
};

// One of the new home designs over the home's reads: the design draws once every read is in,
// so no design shows half a day.
export function DesignedHome({
  design,
  checkIn,
}: {
  design: Exclude<HomeDesignId, "current">;
  checkIn: CheckInButton;
}) {
  const { data, error, retry } = useHomeData();
  if (error !== null) {
    return (
      <Page>
        <PageHeader title="Home" />
        <ErrorState variant="page" error={error} onRetry={retry} />
      </Page>
    );
  }
  if (data === undefined) {
    return (
      <Page busy>
        <Skeleton className="h-64 w-full rounded-xl md:h-80" />
        <div aria-hidden className="grid gap-4 md:grid-cols-2 xl:grid-cols-4">
          <Skeleton className="h-40 rounded-xl" />
          <Skeleton className="h-40 rounded-xl" />
          <Skeleton className="h-40 rounded-xl" />
          <Skeleton className="h-40 rounded-xl" />
        </div>
      </Page>
    );
  }
  const Design = designs[design];
  return <Design data={data} checkIn={checkIn} />;
}
