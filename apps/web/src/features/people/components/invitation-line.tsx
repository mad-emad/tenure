import { DateText } from "@/components/shared/format";
import type { NullableOfInvitationState } from "@/lib/api/generated/model";
import { invitationText } from "../labels";

/** An Invited person's invitation state (PPL-24), with the expiry of a sent link as a date. */
export function InvitationLine({
  state,
  expiresAt,
}: {
  state: NullableOfInvitationState;
  expiresAt: string | null;
}) {
  const text = invitationText(state);
  if (text === null) {
    return null;
  }
  return (
    <span>
      {text}
      {state === "sent" && expiresAt !== null && (
        <>
          , expires <DateText value={expiresAt} />
        </>
      )}
    </span>
  );
}
