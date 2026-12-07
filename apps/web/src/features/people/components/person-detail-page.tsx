"use client";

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

// The private profile (PPL-62) in tabs (M13). Attendance, leave, pay and the other modules' tabs
// join here when their packages land; comments load only when their tab opens (PERF-11).
function PrivateProfile({
  person,
  profile,
}: {
  person: GetEmployeeResponse;
  profile: GetEmployeeProfileResponse;
}) {
  const [tab, setTab] = useTabParam("tab", "overview");
  const tabs = [
    { value: "overview", label: "Overview" },
    { value: "employment", label: "Employment" },
    { value: "contact", label: "Contact" },
    ...(profile.can.comment ? [{ value: "comments", label: "Comments" }] : []),
  ];
  return (
    <Tabs label="Profile sections" tabs={tabs} value={tab} onValueChange={setTab}>
      <TabsContent value="overview">
        <OverviewSection person={person} profile={profile} />
      </TabsContent>
      <TabsContent value="employment">
        <EmploymentSection profile={profile} />
      </TabsContent>
      <TabsContent value="contact">
        <ContactSection profile={profile} />
      </TabsContent>
      {profile.can.comment && (
        <TabsContent value="comments">
          <RecordComments employeeId={profile.id} />
        </TabsContent>
      )}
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

export function PersonDetailPage({ id }: { id: string }) {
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
        <CardSection person={person} />
      ) : (
        <>
          <StateLine profile={details} />
          <PrivateProfile person={person} profile={details} />
        </>
      )}
    </Page>
  );
}
