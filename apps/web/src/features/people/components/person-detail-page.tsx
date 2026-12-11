"use client";

import type { ReactNode } from "react";
import { Avatar } from "@/components/shared/avatar";
import { DateText } from "@/components/shared/format";
import { ErrorState } from "@/components/shared/error-state";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { PageSkeleton } from "@/components/shared/skeletons";
import { StatusBadge } from "@/components/shared/status-badge";
import { Tabs, useTabParam } from "@/components/shared/url-tabs";
import { TabsContent } from "@/components/ui/tabs";
import type { GetEmployeeProfileResponse, GetEmployeeResponse } from "@/lib/api/generated/model";
import { useGetEmployee, useGetEmployeeProfile } from "@/lib/api/generated/people/people";
import { personStatus } from "../labels";
import { InvitationLine } from "./invitation-line";
import { PersonActions } from "./person-actions";
import { CardSection, ContactSection, EmploymentSection, OverviewSection } from "./person-sections";
import { RecordComments } from "./record-comments";

function StateLine({ profile }: { profile: GetEmployeeProfileResponse }) {
  return (
    <div className="flex flex-wrap items-center gap-2 text-sm text-muted-foreground">
      <StatusBadge status={personStatus(profile.state, profile.accessSuspended)} />
      {profile.state !== "ended" && profile.endDate !== null && (
        <span>
          Leaving on <DateText value={profile.endDate} />
        </span>
      )}
      {profile.state === "invited" && (
        <InvitationLine state={profile.invitationState} expiresAt={profile.invitationExpiresAt} />
      )}
    </div>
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
      <div className="flex items-center gap-4">
        <Avatar name={card.name} pictureUrl={card.pictureUrl} size={64} decorative />
        <div className="min-w-0 flex-1">
          <PageHeader
            title={card.name}
            description={subtitle === "" ? undefined : subtitle}
            actions={
              details === null ? undefined : (
                <PersonActions profile={details} manager={person.reportingManager} />
              )
            }
          />
        </div>
      </div>
      {details === null ? (
        <>
          <CardSection person={person} />
          <section className="grid gap-3">
            <h2 className="font-semibold">Praise</h2>
            {moduleTabs.praise}
          </section>
        </>
      ) : (
        <>
          <StateLine profile={details} />
          <PrivateProfile person={person} profile={details} moduleTabs={moduleTabs} />
        </>
      )}
    </Page>
  );
}
