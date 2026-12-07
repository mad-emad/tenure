"use client";

import { FlagIcon, UsersIcon } from "lucide-react";
import { type ReactNode, useState } from "react";
import { EmptyState } from "@/components/shared/empty-state";
import { ErrorState } from "@/components/shared/error-state";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { CardSkeleton } from "@/components/shared/skeletons";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import type { AboutResponse } from "@/lib/api/generated/model";
import { useGetAbout } from "@/lib/api/generated/organization/organization";
import { useSession } from "@/lib/session/session-provider";
import { todayIn } from "../schemas";
import { DeleteDialogs, type Editing, ImageDialogs } from "./about-dialogs";
import { Board, Milestones } from "./about-lists";
import { AboutTextsDialog } from "./about-texts-dialog";
import { BoardMemberFormDialog } from "./board-member-form-dialog";
import { MilestoneFormDialog } from "./milestone-form-dialog";

function Section({
  title,
  action,
  children,
}: {
  title: string;
  action?: ReactNode;
  children: ReactNode;
}) {
  return (
    <section className="flex flex-col gap-3">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h2 className="text-lg font-semibold">{title}</h2>
        {action}
      </div>
      {children}
    </section>
  );
}

// The hero image and text, the mission and the values; a section with no text is not shown
// (ORG-41).
function Texts({ about }: { about: AboutResponse }) {
  return (
    <>
      {about.heroImageUrl === null && about.heroText === "" ? null : (
        <Card>
          <CardContent className="flex flex-col gap-4">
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
          </CardContent>
        </Card>
      )}
      {about.missionText === "" ? null : (
        <Section title="Mission">
          <p className="text-sm whitespace-pre-line text-muted-foreground">{about.missionText}</p>
        </Section>
      )}
      {about.valuesText === "" ? null : (
        <Section title="Values">
          <ul className="flex flex-col gap-1 text-sm">
            {about.valuesText
              .split("\n")
              .filter((line) => line.trim() !== "")
              .map((line) => (
                <li key={line}>{line}</li>
              ))}
          </ul>
        </Section>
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
      <Button variant="outline" size="sm" onClick={() => setEditing(next)}>
        {label}
      </Button>
    ) : undefined;
  const showMilestones = canEdit || about.milestones.length > 0;
  const showBoard = canEdit || about.boardMembers.length > 0;

  return (
    <div className="flex flex-col gap-8">
      <Texts about={about} />
      {showMilestones ? (
        <Section
          title="Milestones"
          action={add("Add milestone", { kind: "milestone", milestone: null })}
        >
          {about.milestones.length === 0 ? (
            <EmptyState icon={FlagIcon} title="No milestones yet." />
          ) : (
            <Milestones milestones={about.milestones} canEdit={canEdit} onEdit={setEditing} />
          )}
        </Section>
      ) : null}
      {showBoard ? (
        <Section title="Board" action={add("Add board member", { kind: "member", member: null })}>
          {about.boardMembers.length === 0 ? (
            <EmptyState icon={UsersIcon} title="No board members yet." />
          ) : (
            <Board members={about.boardMembers} canEdit={canEdit} onEdit={setEditing} />
          )}
        </Section>
      ) : null}
      {canEdit ? (
        <div className="flex flex-wrap gap-2" data-print="hide">
          <Button variant="outline" onClick={() => setEditing({ kind: "texts" })}>
            Edit texts
          </Button>
          <Button variant="outline" onClick={() => setEditing({ kind: "hero" })}>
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
            <EmptyState title="An Admin has not written the About page yet" />
          ) : null}
          <AboutContent about={about.data} canEdit={capabilities.isAdmin} />
        </>
      )}
    </Page>
  );
}
