"use client";

import { PlusIcon, TrashIcon } from "lucide-react";
import { Avatar } from "@/components/shared/avatar";
import { EmptyState } from "@/components/shared/empty-state";
import { ErrorState } from "@/components/shared/error-state";
import { notify } from "@/components/shared/notify";
import { CardSkeleton, TableSkeleton } from "@/components/shared/skeletons";
import { StatusBadge } from "@/components/shared/status-badge";
import { type Status, statuses } from "@/components/shared/status-tones";
import { TagDot, tagColorNames, tagColors } from "@/components/shared/tag-dot";
import { UserCell } from "@/components/shared/user-cell";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardDescription, CardHeader, CardLink, CardTitle } from "@/components/ui/card";
import { IconButton } from "@/components/ui/icon-button";
import { routes } from "@/lib/routes";
import { GallerySection } from "./gallery-section";

const buttonVariants = ["default", "secondary", "outline", "ghost", "destructive", "link"] as const;
// Object.keys keeps the table's order; every key is a Status by construction.
const statusNames = Object.keys(statuses).filter((name): name is Status => name in statuses);

function ButtonsAndBadges() {
  return (
    <GallerySection title="Buttons, badges and toasts">
      <div className="flex flex-wrap gap-2">
        {buttonVariants.map((variant) => (
          <Button key={variant} variant={variant}>
            {variant}
          </Button>
        ))}
        <Button pending>Saving</Button>
        <Button size="sm">Small</Button>
        <Button size="lg">Large</Button>
        <IconButton label="Add">
          <PlusIcon aria-hidden />
        </IconButton>
        <IconButton label="Delete" variant="destructive" size="sm">
          <TrashIcon aria-hidden />
        </IconButton>
      </div>
      <div className="flex flex-wrap items-center gap-2">
        <Badge>12</Badge>
        <Badge variant="secondary">Annual leave</Badge>
        <Badge variant="outline">Outline</Badge>
        <Button variant="outline" onClick={() => notify.success("Department saved.")}>
          Success toast
        </Button>
        <Button
          variant="outline"
          onClick={() => notify.error("The department could not be saved.")}
        >
          Error toast
        </Button>
      </div>
    </GallerySection>
  );
}

function StatusesAndTags() {
  return (
    <GallerySection title="Statuses, tags and people">
      <div className="flex flex-wrap gap-3">
        {statusNames.map((status) => (
          <StatusBadge key={status} status={status} />
        ))}
      </div>
      <div className="flex flex-wrap gap-4">
        {tagColors.map((color) => (
          <span key={color} className="flex items-center gap-2 text-sm">
            <TagDot color={color} />
            {tagColorNames[color]}
          </span>
        ))}
      </div>
      <div className="flex flex-wrap items-center gap-4">
        <Avatar name="Ana Lee" pictureUrl={null} size={24} />
        <Avatar name="Ana Lee" pictureUrl={null} size={32} />
        <Avatar name="Ana Lee" pictureUrl={null} size={40} />
        <Avatar name="Ana Lee" pictureUrl={null} size={64} />
        <UserCell
          person={{ displayName: "Jonas Pike", pictureUrl: null, secondary: "Accountant" }}
        />
      </div>
    </GallerySection>
  );
}

function CardsAndStates() {
  return (
    <GallerySection title="Cards and states">
      <div className="grid gap-4 md:grid-cols-2">
        <Card>
          <CardHeader>
            <CardTitle>Card</CardTitle>
            <CardDescription>Groups content inside the app.</CardDescription>
          </CardHeader>
        </Card>
        <CardLink href={routes.home}>
          <CardHeader>
            <CardTitle>Interactive card</CardTitle>
            <CardDescription>The whole card is a link.</CardDescription>
          </CardHeader>
        </CardLink>
      </div>
      <Card>
        <EmptyState title="No departments yet." action={<Button>Add department</Button>} />
      </Card>
      <Card>
        <EmptyState
          variant="no-results"
          title="Nothing matches the search."
          onClearFilters={() => undefined}
        />
      </Card>
      <Card>
        <ErrorState error={new Error("offline")} onRetry={() => undefined} />
      </Card>
      <TableSkeleton columns={["Name", "Head", "People"]} />
      <CardSkeleton />
    </GallerySection>
  );
}

export function BasicsGallery() {
  return (
    <>
      <ButtonsAndBadges />
      <StatusesAndTags />
      <CardsAndStates />
    </>
  );
}
