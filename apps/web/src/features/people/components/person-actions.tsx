"use client";

import { PenIcon } from "@solar-icons/react/linear/pen";
import { GalleryEditIcon } from "@solar-icons/react/linear/gallery-edit";
import { MenuDotsIcon } from "@solar-icons/react/linear/menu-dots";
import { useRouter } from "next/navigation";
import { useState } from "react";
import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { notify } from "@/components/shared/notify";
import { Button } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import type {
  EmployeeCard,
  GetEmployeeProfileResponse,
  LinkDelivery,
} from "@/lib/api/generated/model";
import {
  useCancelInvitation,
  useClearEndDate,
  useIssuePasswordResetLink,
  useRestoreAccess,
  useSendInvitation,
  useSetCompensationHolder,
  useSuspendAccess,
} from "@/lib/api/generated/people/people";
import { routes } from "@/lib/routes";
import { useInvalidatePeople } from "../hooks/use-invalidate-people";
import { demoPersonNote } from "../labels";
import { EditPersonSheet } from "./edit-person-sheet";
import { AccountKindDialog, EndEmploymentDialog, WorkEmailDialog } from "./lifecycle-dialogs";
import { type IssuedLink, LinkDeliveryDialog } from "./link-delivery-dialog";
import { ContactDialog, PictureDialog } from "./own-profile-dialogs";
import { ReactivateDialog } from "./reactivate-dialog";

type Open =
  | "edit"
  | "workEmail"
  | "accountKind"
  | "end"
  | "reactivate"
  | "cancelInvitation"
  | "clearEndDate"
  | "suspend"
  | "restore"
  | "compensation"
  | "contact"
  | "picture";

type Item = { key: Open | "invite" | "reset"; label: string; when: boolean };

function menuItems(profile: GetEmployeeProfileResponse): Item[][] {
  const { can } = profile;
  const ending = profile.endDate !== null;
  const groups: Item[][] = [
    [
      { key: "edit", label: "Edit", when: can.edit },
      { key: "workEmail", label: "Change work email", when: can.changeWorkEmail },
      { key: "accountKind", label: "Change account kind", when: can.changeAccountKind },
      {
        key: "compensation",
        label: profile.holdsCompensationPermission
          ? "Revoke compensation permission"
          : "Grant compensation permission",
        when: can.changeCompensationPermission,
      },
    ],
    [
      {
        key: "invite",
        label: profile.invitationState === "notInvited" ? "Send invitation" : "Resend invitation",
        when: can.invite,
      },
      { key: "reset", label: "Send reset link", when: can.issuePasswordResetLink },
      { key: "suspend", label: "Suspend access", when: can.suspendAccess },
      { key: "restore", label: "Restore access", when: can.restoreAccess },
    ],
    [
      { key: "end", label: ending ? "Change end date" : "End employment", when: can.endEmployment },
      { key: "clearEndDate", label: "Clear end date", when: can.clearEndDate },
      { key: "reactivate", label: "Reactivate", when: can.reactivate },
      { key: "cancelInvitation", label: "Cancel invitation", when: can.cancelInvitation },
    ],
  ];
  return groups
    .map((group) => group.filter((item) => item.when))
    .filter((group) => group.length > 0);
}

/** The note shown, disabled, in an Admin's menu on a demo person (DEMO-22); null otherwise. */
const demoNoteOf = (profile: GetEmployeeProfileResponse): string | null =>
  profile.isDemoPerson && profile.can.edit ? demoPersonNote : null;

/** The link to show when the API did not email it (PPL-22, M05); null once emailed. */
function shownLink(name: string, delivery: LinkDelivery): IssuedLink | null {
  const { link, expiresAt } = delivery;
  return link === null ? null : { name, link, expiresAt };
}

// The linking actions: an invitation (PPL-20 to PPL-22) and a reset link (M05). Emailed, they
// confirm with a toast; otherwise the link is shown once to copy.
function useLinkActions(profile: GetEmployeeProfileResponse, show: (link: IssuedLink) => void) {
  const invalidate = useInvalidatePeople(profile.id);
  const invite = useSendInvitation({ mutation: { onSuccess: invalidate } });
  const reset = useIssuePasswordResetLink();
  async function issue(kind: "invite" | "reset") {
    try {
      const delivery =
        kind === "invite"
          ? await invite.mutateAsync({ id: profile.id })
          : await reset.mutateAsync({ id: profile.id });
      const link = shownLink(profile.name, delivery);
      if (link === null) {
        notify.success(kind === "invite" ? "Invitation sent." : "Reset link sent.");
      } else {
        show(link);
      }
    } catch (error) {
      notify.problem(error);
    }
  }
  return issue;
}

// The confirmations of the one-step actions (UI-48): suspend, restore, clear the end date,
// grant or revoke the compensation permission, and cancel an invitation (typed: it removes the
// record, PPL-43).
function Confirmations({
  profile,
  open,
  onClose,
}: {
  profile: GetEmployeeProfileResponse;
  open: Open | null;
  onClose: () => void;
}) {
  const router = useRouter();
  const invalidate = useInvalidatePeople(profile.id);
  const options = { mutation: { onSuccess: invalidate } };
  const suspend = useSuspendAccess(options);
  const restore = useRestoreAccess(options);
  const clear = useClearEndDate(options);
  const compensation = useSetCompensationHolder(options);
  // The record is gone after a cancel, so only the lists are refreshed, not its own queries.
  const invalidateLists = useInvalidatePeople();
  const cancel = useCancelInvitation({ mutation: { onSuccess: invalidateLists } });
  const holds = profile.holdsCompensationPermission;
  const { id, name } = profile;
  const props = (key: Open) => ({ open: open === key, onOpenChange: () => onClose() });

  return (
    <>
      <ConfirmDialog
        {...props("suspend")}
        destructive
        title={`Suspend access for ${name}?`}
        description="They are signed out and cannot sign in until access is restored. Their records stay as they are."
        confirmLabel="Suspend access"
        onConfirm={() =>
          suspend.mutateAsync({ id }).then(() => notify.success("Access suspended."))
        }
      />
      <ConfirmDialog
        {...props("restore")}
        title={`Restore access for ${name}?`}
        description="They can sign in again."
        confirmLabel="Restore access"
        onConfirm={() => restore.mutateAsync({ id }).then(() => notify.success("Access restored."))}
      />
      <ConfirmDialog
        {...props("clearEndDate")}
        title={`Clear the end date of ${name}?`}
        description="Their employment continues with no end date."
        confirmLabel="Clear end date"
        onConfirm={() => clear.mutateAsync({ id }).then(() => notify.success("End date cleared."))}
      />
      <ConfirmDialog
        {...props("compensation")}
        destructive={holds}
        title={`${holds ? "Revoke" : "Grant"} the compensation permission ${holds ? "from" : "to"} ${name}?`}
        description={
          holds
            ? "They will no longer see or change anyone's pay."
            : "They will see and change everyone's pay."
        }
        confirmLabel={holds ? "Revoke permission" : "Grant permission"}
        onConfirm={() =>
          compensation
            .mutateAsync({ id, data: { holds: !holds } })
            .then(() => notify.success(holds ? "Permission revoked." : "Permission granted."))
        }
      />
      <ConfirmDialog
        {...props("cancelInvitation")}
        variant="typed"
        recordName={name}
        title={`Cancel the invitation of ${name}?`}
        description="This removes the person and their invitation. It cannot be undone."
        confirmLabel="Cancel invitation"
        onConfirm={() =>
          cancel.mutateAsync({ id }).then(() => {
            notify.success("Invitation cancelled.");
            router.push(routes.admin.employees);
          })
        }
      />
    </>
  );
}

// `note` is shown, disabled, where hidden actions would be (DEMO-22).
function ActionsMenu({
  groups,
  name,
  note,
  onPick,
}: {
  groups: Item[][];
  name: string;
  note: string | null;
  onPick: (key: Item["key"]) => void;
}) {
  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>
        <Button variant="outline" aria-label={`Actions for ${name}`}>
          <MenuDotsIcon aria-hidden />
          Actions
        </Button>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="end">
        {groups.map((group, index) => (
          <div key={group[0]?.key ?? index}>
            {index > 0 && <DropdownMenuSeparator />}
            {group.map((item) => (
              <DropdownMenuItem key={item.key} onSelect={() => onPick(item.key)}>
                {item.label}
              </DropdownMenuItem>
            ))}
          </div>
        ))}
        {note !== null && (
          <>
            <DropdownMenuSeparator />
            <DropdownMenuItem disabled>{note}</DropdownMenuItem>
          </>
        )}
      </DropdownMenuContent>
    </DropdownMenu>
  );
}

// What the viewer may do on a person's private profile, from the API's flags (API-25): their own
// contact details and picture, and an Admin's actions in one menu.
export function PersonActions({
  profile,
  manager,
}: {
  profile: GetEmployeeProfileResponse;
  manager: EmployeeCard | null;
}) {
  const [open, setOpen] = useState<Open | null>(null);
  const [links, setLinks] = useState<IssuedLink | null>(null);
  const issue = useLinkActions(profile, setLinks);
  const close = () => setOpen(null);
  const groups = menuItems(profile);
  const pick = (key: Item["key"]) =>
    key === "invite" || key === "reset" ? void issue(key) : setOpen(key);

  return (
    <>
      {profile.can.editOwnContact && (
        <>
          <Button variant="outline" onClick={() => setOpen("picture")}>
            <GalleryEditIcon aria-hidden />
            Change picture
          </Button>
          <Button variant="outline" onClick={() => setOpen("contact")}>
            <PenIcon aria-hidden />
            Edit contact details
          </Button>
        </>
      )}
      {groups.length > 0 && (
        <ActionsMenu groups={groups} name={profile.name} note={demoNoteOf(profile)} onPick={pick} />
      )}
      {open === "edit" && <EditPersonSheet profile={profile} manager={manager} onClose={close} />}
      {open === "workEmail" && <WorkEmailDialog profile={profile} onClose={close} />}
      {open === "accountKind" && <AccountKindDialog profile={profile} onClose={close} />}
      {open === "end" && <EndEmploymentDialog profile={profile} onClose={close} />}
      {open === "reactivate" && (
        <ReactivateDialog profile={profile} onClose={close} onLink={setLinks} />
      )}
      {open === "contact" && <ContactDialog profile={profile} onClose={close} />}
      {open === "picture" && <PictureDialog profile={profile} onClose={close} />}
      <Confirmations profile={profile} open={open} onClose={close} />
      {links !== null && (
        <LinkDeliveryDialog title="Link to share" links={[links]} onClose={() => setLinks(null)} />
      )}
    </>
  );
}
