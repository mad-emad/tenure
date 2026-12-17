"use client";

import { CameraIcon } from "@solar-icons/react/linear/camera";
import { type ReactNode, useState } from "react";
import { Avatar } from "@/components/shared/avatar";
import { DateText } from "@/components/shared/format";
import { ErrorState } from "@/components/shared/error-state";
import { Page } from "@/components/shared/page";
import { PageSkeleton } from "@/components/shared/skeletons";
import { StatusBadge } from "@/components/shared/status-badge";
import { TitleFrame } from "@/components/shared/title-frame";
import { Tabs, useTabParam } from "@/components/shared/url-tabs";
import { IconButton } from "@/components/ui/icon-button";
import { TabsContent } from "@/components/ui/tabs";
import type { GetEmployeeProfileResponse, GetEmployeeResponse } from "@/lib/api/generated/model";
import { useGetEmployee, useGetEmployeeProfile } from "@/lib/api/generated/people/people";
import { invitationText, personStatus } from "../labels";
import { InvitationLine } from "./invitation-line";
import { PictureDialog } from "./own-profile-dialogs";
import { PersonActions } from "./person-actions";
import { CardSection, ContactSection, EmploymentSection, OverviewSection } from "./person-sections";
import { RecordComments } from "./record-comments";

// A part of the line under the name. Each carries its dot ahead of it, and the line is pulled back
// by the dot's width inside a clipping frame, so the dot of a part that opens a line is cut away:
// on a phone no line begins or ends on a dot.
const part =
  "relative ps-3.5 before:absolute before:inset-y-0 before:start-0 before:flex before:w-3.5 before:items-center before:justify-center before:content-['·']";

// Under the name, on one line that wraps: the job title and the department, then, for those who
// see the private profile, the state as a badge and what is pending (a leaving date, an
// invitation), each parted from the last by a dot.
function Subtitle({
  subtitle,
  profile,
}: {
  subtitle: string;
  profile: GetEmployeeProfileResponse | null;
}) {
  if (subtitle === "" && profile === null) {
    return null;
  }
  const leavingOn = profile === null || profile.state === "ended" ? null : profile.endDate;
  const invited = profile?.state === "invited" && invitationText(profile.invitationState) !== null;
  return (
    <div className="overflow-hidden text-sm text-muted-foreground">
      <div className="-ms-3.5 flex flex-wrap items-center gap-y-1">
        {subtitle === "" ? null : <span className={part}>{subtitle}</span>}
        {profile === null ? null : (
          <span className={part}>
            <StatusBadge status={personStatus(profile.state, profile.accessSuspended)} />
          </span>
        )}
        {leavingOn === null ? null : (
          <span className={part}>
            Leaving on <DateText value={leavingOn} />
          </span>
        )}
        {invited ? (
          <span className={part}>
            <InvitationLine
              state={profile.invitationState}
              expiresAt={profile.invitationExpiresAt}
            />
          </span>
        ) : null}
      </div>
    </div>
  );
}

// The viewer's own picture is changed on the picture: a small round button on its lower end
// corner, which opens the picture dialog (X-33).
function PictureButton({ profile }: { profile: GetEmployeeProfileResponse }) {
  const [open, setOpen] = useState(false);
  return (
    <>
      <IconButton
        variant="secondary"
        label="Change picture"
        data-print="hide"
        className="absolute -end-0.5 -bottom-0.5 size-6 rounded-full ring-2 ring-background [&_svg]:size-3.5"
        onClick={() => setOpen(true)}
      >
        <CameraIcon aria-hidden />
      </IconButton>
      {open ? <PictureDialog profile={profile} onClose={() => setOpen(false)} /> : null}
    </>
  );
}

/**
 * The other modules' profile tabs (D79), placed by the route as the shell places its slots
 * (WEB-33), because a feature does not import another feature.
 */
export type ModuleTabs = {
  attendance: ReactNode;
  leave: ReactNode;
  compensation: ReactNode;
  loans: ReactNode;
  expenses: ReactNode;
  documents: ReactNode;
  assets: ReactNode;
  history: ReactNode;
  praise: ReactNode;
};

type ProfileTab = {
  value: string;
  label: string;
  /** Whether the API lets the caller see it; absent means everyone who sees the profile. */
  shown?: boolean;
  content: ReactNode;
};

// The private profile (PPL-62) in M13's tab order. The API's `can` flags decide which tabs show,
// and each tab's endpoint enforces its own access. A tab's content loads only when it opens
// (PERF-11).
function PrivateProfile({
  person,
  profile,
  moduleTabs,
}: {
  person: GetEmployeeResponse;
  profile: GetEmployeeProfileResponse;
  moduleTabs: ModuleTabs;
}) {
  const [tab, setTab] = useTabParam("tab", "overview");
  const id = profile.id;
  const all: ProfileTab[] = [
    {
      value: "overview",
      label: "Overview",
      content: <OverviewSection person={person} profile={profile} />,
    },
    { value: "employment", label: "Employment", content: <EmploymentSection profile={profile} /> },
    { value: "contact", label: "Contact", content: <ContactSection profile={profile} /> },
    { value: "attendance", label: "Attendance", content: moduleTabs.attendance },
    { value: "leave", label: "Leave", content: moduleTabs.leave },
    {
      value: "compensation",
      label: "Compensation",
      shown: profile.can.viewPay,
      content: moduleTabs.compensation,
    },
    { value: "loans", label: "Loans", content: moduleTabs.loans },
    { value: "expenses", label: "Expenses", content: moduleTabs.expenses },
    { value: "documents", label: "Documents", content: moduleTabs.documents },
    { value: "assets", label: "Assets", content: moduleTabs.assets },
    {
      value: "comments",
      label: "Comments",
      shown: profile.can.comment,
      content: <RecordComments employeeId={id} />,
    },
    {
      value: "praise",
      label: "Praise",
      content: moduleTabs.praise,
    },
    {
      value: "history",
      label: "History",
      shown: profile.can.viewHistory,
      content: moduleTabs.history,
    },
  ];
  const tabs = all.filter((t) => t.shown !== false);
  return (
    <Tabs label="Profile sections" tabs={tabs} value={tab} onValueChange={setTab}>
      {tabs.map((t) => (
        <TabsContent key={t.value} value={t.value}>
          {t.content}
        </TabsContent>
      ))}
    </Tabs>
  );
}

// A person's page (02-rules/people.md PPL-62): the directory card and reporting line for everyone
// signed in; for self and Admins the private profile, whose actions follow the API's flags.
// The card for everyone, then the private profile when the API allows it (`can.viewProfile`).
function usePerson(id: string) {
  const person = useGetEmployee(id);
  const viewProfile = person.data?.can.viewProfile ?? false;
  const profile = useGetEmployeeProfile(id, { query: { enabled: viewProfile } });
  const pending = person.isPending || (viewProfile && profile.isPending);
  const error = person.error ?? (viewProfile ? profile.error : null);
  const retry = () => void (person.isError ? person.refetch() : profile.refetch());
  const details = viewProfile ? (profile.data ?? null) : null;
  return { person: person.data, details, pending, error, retry };
}

export function PersonDetailPage({ id, moduleTabs }: { id: string; moduleTabs: ModuleTabs }) {
  const { person, details, pending, error, retry } = usePerson(id);
  if (pending) {
    return <PageSkeleton />;
  }
  if (person === undefined || error !== null) {
    return <ErrorState variant="page" error={error} onRetry={retry} />;
  }
  const { card } = person;
  const subtitle = [card.jobTitle, card.departmentName].filter(Boolean).join(" · ");

  return (
    <Page>
      {/* The picture, then the name with the actions at the far end of its line, and under them
          the line of facts across the full width, so the title, department and state fit one
          line on a phone. */}
      <header className="flex items-center gap-4">
        <div className="relative shrink-0">
          <Avatar name={card.name} pictureUrl={card.pictureUrl} size={64} decorative />
          {details?.can.editOwnContact ? <PictureButton profile={details} /> : null}
        </div>
        <div className="flex min-w-0 flex-1 flex-col">
          <div className="mt-0.5 mb-2 flex items-center gap-2">
            <TitleFrame className="my-0 min-w-0">{card.name}</TitleFrame>
            {details === null ? null : (
              <div data-print="hide" className="ms-auto shrink-0">
                <PersonActions profile={details} manager={person.reportingManager} />
              </div>
            )}
          </div>
          <Subtitle subtitle={subtitle} profile={details} />
        </div>
      </header>
      {details === null ? (
        <>
          <CardSection person={person} />
          <section className="grid gap-3">
            <h2 className="font-semibold">Praise</h2>
            {moduleTabs.praise}
          </section>
        </>
      ) : (
        <PrivateProfile person={person} profile={details} moduleTabs={moduleTabs} />
      )}
    </Page>
  );
}
