import type { ReactNode } from "react";
import { EmptyState } from "@/components/shared/empty-state";
import { DateText } from "@/components/shared/format";
import { UserCell } from "@/components/shared/user-cell";
import { Card } from "@/components/ui/card";
import type {
  EmployeeCard,
  GetEmployeeProfileResponse,
  GetEmployeeResponse,
} from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";
import {
  accountKindLabels,
  endReasonLabels,
  genderLabels,
  maritalStatusLabels,
  noticePeriodLabels,
  timeTypeLabels,
  workTypeLabels,
} from "../labels";

type Row = { label: string; value: ReactNode };

/** Text or "Not given", so an empty field never renders as a blank cell (UI-43). */
const given = (value: string | null) => (value === null || value === "" ? "Not given" : value);

function Details({ title, rows }: { title: string; rows: Row[] }) {
  return (
    <Card className="gap-4 p-4 md:p-6">
      <h2 className="text-base font-semibold">{title}</h2>
      <dl className="grid grid-cols-1 gap-x-6 gap-y-3 text-sm sm:grid-cols-[minmax(10rem,auto)_1fr]">
        {rows.map((row) => (
          <div key={row.label} className="contents">
            <dt className="text-muted-foreground">{row.label}</dt>
            <dd className="min-w-0 break-words">{row.value}</dd>
          </div>
        ))}
      </dl>
    </Card>
  );
}

function PersonLink({ person }: { person: EmployeeCard }) {
  return (
    <UserCell
      person={{
        displayName: person.name,
        pictureUrl: person.pictureUrl,
        secondary: person.jobTitle,
      }}
      href={routes.person(person.id)}
    />
  );
}

/** The reporting line: the manager and the direct reports (PPL-62, ORG-30). */
export function ReportingLine({
  manager,
  reports,
}: {
  manager: EmployeeCard | null;
  reports: EmployeeCard[];
}) {
  return (
    <Card className="gap-4 p-4 md:p-6">
      <h2 className="text-base font-semibold">Reporting line</h2>
      <section aria-label="Reporting manager" className="flex flex-col gap-2">
        <h3 className="text-sm font-medium text-muted-foreground">Reporting manager</h3>
        {manager === null ? (
          <p className="text-sm">No reporting manager</p>
        ) : (
          <PersonLink person={manager} />
        )}
      </section>
      <section aria-label="Direct reports" className="flex flex-col gap-2">
        <h3 className="text-sm font-medium text-muted-foreground">Direct reports</h3>
        {reports.length === 0 ? (
          <EmptyState title="No direct reports" />
        ) : (
          <ul className="flex flex-col gap-3">
            {reports.map((report) => (
              <li key={report.id}>
                <PersonLink person={report} />
              </li>
            ))}
          </ul>
        )}
      </section>
    </Card>
  );
}

/** What everyone signed in sees of a person: the directory card (PPL-60, PPL-62). */
export function CardSection({ person }: { person: GetEmployeeResponse }) {
  const { card } = person;
  return (
    <div className="grid gap-4 lg:grid-cols-2">
      <Details
        title="Work"
        rows={[
          { label: "Job title", value: given(card.jobTitle) },
          { label: "Department", value: card.departmentName ?? "None" },
          {
            label: "Work email",
            value: (
              <a href={`mailto:${card.workEmail}`} className="underline-offset-4 hover:underline">
                {card.workEmail}
              </a>
            ),
          },
        ]}
      />
      <ReportingLine manager={person.reportingManager} reports={person.directReports} />
    </div>
  );
}

/** The private profile's overview: the card, the reporting line and personal details. */
export function OverviewSection({
  person,
  profile,
}: {
  person: GetEmployeeResponse;
  profile: GetEmployeeProfileResponse;
}) {
  return (
    <div className="grid gap-4 lg:grid-cols-2">
      <Details
        title="Personal"
        rows={[
          {
            label: "Gender",
            value: profile.gender === null ? "Not given" : genderLabels[profile.gender],
          },
          {
            label: "Date of birth",
            value:
              profile.dateOfBirth === null ? "Not given" : <DateText value={profile.dateOfBirth} />,
          },
          { label: "Nationality", value: given(profile.nationality) },
          {
            label: "Marital status",
            value:
              profile.maritalStatus === null
                ? "Not given"
                : maritalStatusLabels[profile.maritalStatus],
          },
        ]}
      />
      <ReportingLine manager={person.reportingManager} reports={profile.directReports} />
    </div>
  );
}

export function EmploymentSection({ profile }: { profile: GetEmployeeProfileResponse }) {
  const rows: Row[] = [
    { label: "Employee number", value: profile.employeeNumber },
    { label: "Company", value: profile.companyName },
    { label: "Department", value: profile.departmentName ?? "None" },
    { label: "Job title", value: given(profile.jobTitle) },
    { label: "Work email", value: profile.workEmail },
    { label: "Joining date", value: <DateText value={profile.joiningDate} /> },
    { label: "Work type", value: workTypeLabels[profile.workType] },
    { label: "Time type", value: timeTypeLabels[profile.timeType] },
    { label: "Notice period", value: noticePeriodLabels[profile.noticePeriod] },
    { label: "Work location", value: given(profile.workLocation) },
    { label: "Account kind", value: accountKindLabels[profile.accountKind] },
  ];
  if (profile.accountKind === "admin") {
    rows.push({
      label: "Compensation permission",
      value: profile.holdsCompensationPermission ? "Holds it" : "Does not hold it",
    });
  }
  if (profile.endDate !== null) {
    rows.push({ label: "Last working day", value: <DateText value={profile.endDate} /> });
    rows.push({
      label: "Reason",
      value: profile.endReason === null ? "Not given" : endReasonLabels[profile.endReason],
    });
  }
  return <Details title="Employment" rows={rows} />;
}

export function ContactSection({ profile }: { profile: GetEmployeeProfileResponse }) {
  return (
    <div className="grid gap-4 lg:grid-cols-2">
      <Details
        title="Contact"
        rows={[
          { label: "Phone", value: given(profile.phone) },
          { label: "Personal email", value: given(profile.personalEmail) },
          {
            label: "Address",
            value: <span className="whitespace-pre-wrap">{given(profile.address)}</span>,
          },
        ]}
      />
      <Details
        title="Emergency contact"
        rows={[
          { label: "Name", value: given(profile.emergencyContactName) },
          { label: "Phone", value: given(profile.emergencyContactPhone) },
          { label: "Relationship", value: given(profile.emergencyContactRelation) },
        ]}
      />
    </div>
  );
}
