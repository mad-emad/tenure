import type { Status } from "@/components/shared/status-tones";
import type {
  AccountKind,
  EmployeeCard,
  EmploymentEndReason,
  ImportRowAction,
  LifecycleState,
  NoticePeriod,
  NullableOfGender,
  NullableOfInvitationState,
  NullableOfMaritalStatus,
  TimeType,
  WorkType,
} from "@/lib/api/generated/model";
import type { PersonOption } from "@/components/shared/person-picker";

// The interface labels of the People values (02-rules/people.md PPL-02, PPL-24, PPL-52), and the
// mappings from API values to what the pages show.

type Labels<T extends string> = Record<T, string>;

export const workTypeLabels: Labels<WorkType> = {
  permanent: "Permanent",
  contract: "Contract",
  internship: "Internship",
};

export const timeTypeLabels: Labels<TimeType> = {
  fullTime: "Full time",
  partTime: "Part time",
};

export const noticePeriodLabels: Labels<NoticePeriod> = {
  none: "None",
  oneWeek: "One week",
  twoWeeks: "Two weeks",
  oneMonth: "One month",
  twoMonths: "Two months",
  threeMonths: "Three months",
};

export const genderLabels: Labels<NonNullable<NullableOfGender>> = {
  female: "Female",
  male: "Male",
  other: "Other",
  preferNotToSay: "Prefer not to say",
};

export const maritalStatusLabels: Labels<NonNullable<NullableOfMaritalStatus>> = {
  single: "Single",
  married: "Married",
  divorced: "Divorced",
  widowed: "Widowed",
  other: "Other",
};

export const endReasonLabels: Labels<EmploymentEndReason> = {
  resigned: "Resigned",
  terminated: "Terminated",
  other: "Other",
};

export const accountKindLabels: Labels<AccountKind> = {
  employee: "Employee",
  admin: "Admin",
};

export const importActionLabels: Labels<ImportRowAction> = {
  create: "Will create",
  update: "Will update",
  error: "Has errors",
};

/** The options of a select: the generated enum's values, in its order, with their labels. */
export function optionsOf<T extends string>(values: Record<string, T>, labels: Labels<T>) {
  return Object.values(values).map((value) => ({
    value,
    label: labels[value],
  }));
}

/** The status label of a person: suspended access shows over Active (PPL-45, PPL-61). */
export function personStatus(state: LifecycleState, accessSuspended: boolean): Status {
  if (state === "active" && accessSuspended) {
    return "accessSuspended";
  }
  return state;
}

/**
 * The status of a row of the people list: as `personStatus`, and an Active person with a last day
 * ahead reads "Leaving", so the list tells who is on the way out without opening each profile.
 */
export function listStatus(person: {
  state: LifecycleState;
  accessSuspended: boolean;
  leavingOn: string | null;
}): Status {
  const status = personStatus(person.state, person.accessSuspended);
  return status === "active" && person.leavingOn !== null ? "leaving" : status;
}

/** The invitation line of an Invited person (PPL-24). */
export function invitationText(state: NullableOfInvitationState): string | null {
  if (state === null) {
    return null;
  }
  if (state === "sent") {
    return "Invitation sent";
  }
  return state === "expired" ? "Invitation expired" : "Not invited";
}

/** A directory card as a person to pick (a reporting manager, a mention). */
export function toPersonOption(card: EmployeeCard): PersonOption {
  return {
    id: card.id,
    displayName: card.name,
    pictureUrl: card.pictureUrl,
    secondary: card.jobTitle === "" ? card.workEmail : card.jobTitle,
  };
}

/** The text shown where an action on a demo person would be (09-demo.md DEMO-22). */
export const demoPersonNote = "Not available for the demo people.";
