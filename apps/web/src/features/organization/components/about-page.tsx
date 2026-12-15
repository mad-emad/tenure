"use client";

import { PenIcon } from "@solar-icons/react/linear/pen";
import { GalleryEditIcon } from "@solar-icons/react/linear/gallery-edit";
import { AddCircleIcon } from "@solar-icons/react/linear/add-circle";
import { NotebookIcon } from "@solar-icons/react/linear/notebook";
import { FlagIcon } from "@solar-icons/react/linear/flag";
import { UsersGroupRoundedIcon } from "@solar-icons/react/linear/users-group-rounded";
import { useState } from "react";
import { EmptyState } from "@/components/shared/empty-state";
import { ErrorState } from "@/components/shared/error-state";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { CardSkeleton } from "@/components/shared/skeletons";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { PageSection } from "@/components/shared/section-card";
import type { AboutResponse } from "@/lib/api/generated/model";
import { useGetAbout } from "@/lib/api/generated/organization/organization";
import { useSession } from "@/lib/session/session-provider";
import { todayIn } from "../schemas";
import { DeleteDialogs, type Editing, ImageDialogs } from "./about-dialogs";
import { Board, Milestones } from "./about-lists";
import { AboutTextsDialog } from "./about-texts-dialog";
import { BoardMemberFormDialog } from "./board-member-form-dialog";
import { MilestoneFormDialog } from "./milestone-form-dialog";

// The hero image and text, the mission and the values; a section with no text is not shown
// (ORG-41).
function Texts({ about }: { about: AboutResponse }) {
  return (
    <>
      {about.heroImageUrl === null && about.heroText === "" ? null : (
        <Card>
          {about.heroImageUrl === null ? null : (
            <img
              src={about.heroImageUrl}
              alt=""
              width={1280}
              height={320}
              className="h-auto max-h-80 w-full rounded-md object-cover"
            />
          )}
          {about.heroText === "" ? null : (
            <p className="text-lg text-balance whitespace-pre-line">{about.heroText}</p>
          )}
        </Card>
      )}
      {about.missionText === "" ? null : (
        <PageSection title="Mission">
          <p className="text-sm whitespace-pre-line text-muted-foreground">{about.missionText}</p>
        </PageSection>
      )}
      {about.valuesText === "" ? null : (
        <PageSection title="Values">
          <ul className="flex flex-col gap-1 text-sm">
            {about.valuesText
              .split("\n")
              .filter((line) => line.trim() !== "")
              .map((line) => (
                <li key={line}>{line}</li>
              ))}
          </ul>
        </PageSection>
      )}
    </>
  );
}

function Dialogs({
  about,
  editing,
  onClose,
}: {
  about: AboutResponse;
  editing: Editing;
  onClose: () => void;
}) {
  const { organization } = useSession();
  const currentYear = Number(todayIn(organization.timeZone).slice(0, 4));
  if (editing.kind === "texts") {
    return <AboutTextsDialog about={about} onClose={onClose} />;
  }
  if (editing.kind === "milestone") {
    return (
      <MilestoneFormDialog
        milestone={editing.milestone}
        currentYear={currentYear}
        onClose={onClose}
      />
    );
  }
  if (editing.kind === "member") {
    return <BoardMemberFormDialog member={editing.member} onClose={onClose} />;
  }
  // The image dialogs and the delete confirmations each answer for their own kinds.
  return (
    <>
      <ImageDialogs about={about} editing={editing} onClose={onClose} />
      <DeleteDialogs editing={editing} onClose={onClose} />
    </>
  );
}

function AboutContent({ about, canEdit }: { about: AboutResponse; canEdit: boolean }) {
  const [editing, setEditing] = useState<Editing | null>(null);
  const add = (label: string, next: Editing) =>
    canEdit ? (
      <Button variant="outline" onClick={() => setEditing(next)}>
        <AddCircleIcon aria-hidden />
        {label}
      </Button>
    ) : undefined;
  const showMilestones = canEdit || about.milestones.length > 0;
  const showBoard = canEdit || about.boardMembers.length > 0;

  return (
    <div className="flex flex-col gap-8">
      <Texts about={about} />
      {showMilestones ? (
        <PageSection
          title="Milestones"
          action={add("Add milestone", { kind: "milestone", milestone: null })}
        >
          {about.milestones.length === 0 ? (
            <EmptyState icon={FlagIcon} title="No milestones yet." />
          ) : (
            <Milestones milestones={about.milestones} canEdit={canEdit} onEdit={setEditing} />
          )}
        </PageSection>
      ) : null}
      {showBoard ? (
        <PageSection
          title="Board"
          action={add("Add board member", { kind: "member", member: null })}
        >
          {about.boardMembers.length === 0 ? (
            <EmptyState icon={UsersGroupRoundedIcon} title="No board members yet." />
          ) : (
            <Board members={about.boardMembers} canEdit={canEdit} onEdit={setEditing} />
          )}
        </PageSection>
      ) : null}
      {canEdit ? (
        <div className="flex flex-wrap gap-2" data-print="hide">
          <Button variant="outline" onClick={() => setEditing({ kind: "texts" })}>
            <PenIcon aria-hidden />
            Edit texts
          </Button>
          <Button variant="outline" onClick={() => setEditing({ kind: "hero" })}>
            <GalleryEditIcon aria-hidden />
            Change hero image
          </Button>
        </div>
      ) : null}
      {editing === null ? null : (
        <Dialogs about={about} editing={editing} onClose={() => setEditing(null)} />
      )}
    </div>
  );
}

// The About page (ORG-40 to ORG-44): anyone signed in reads it, in the order of ORG-40; an Admin
// edits every part of it in place.
export function AboutPage() {
  const { organization, capabilities } = useSession();
  const about = useGetAbout();
  const empty =
    about.data !== undefined &&
    about.data.heroText === "" &&
    about.data.missionText === "" &&
    about.data.valuesText === "" &&
    about.data.heroImageUrl === null &&
    about.data.milestones.length === 0 &&
    about.data.boardMembers.length === 0;

  return (
    <Page>
      <PageHeader title={`About ${organization.name}`} />
      {about.isPending ? (
        <CardSkeleton />
      ) : about.isError ? (
        <ErrorState variant="page" error={about.error} onRetry={() => void about.refetch()} />
      ) : (
        <>
          {empty && !capabilities.isAdmin ? (
            <EmptyState icon={NotebookIcon} title="An Admin has not written the About page yet" />
          ) : null}
          <AboutContent about={about.data} canEdit={capabilities.isAdmin} />
        </>
      )}
    </Page>
  );
}
