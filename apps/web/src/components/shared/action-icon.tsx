import { createElement } from "react";
import type { Icon as SolarIcon } from "@solar-icons/react/lib/types";
import { AddCircleIcon } from "@solar-icons/react/linear/add-circle";
import { CheckCircleIcon } from "@solar-icons/react/linear/check-circle";
import { CloseCircleIcon } from "@solar-icons/react/linear/close-circle";
import { DisketteIcon } from "@solar-icons/react/linear/diskette";
import { KeyIcon } from "@solar-icons/react/linear/key";
import { Logout2Icon } from "@solar-icons/react/linear/logout-2";
import { PenIcon } from "@solar-icons/react/linear/pen";
import { RestartIcon } from "@solar-icons/react/linear/restart";
import { SendSquareIcon } from "@solar-icons/react/linear/send-square";
import { TrashBinTrashIcon } from "@solar-icons/react/linear/trash-bin-trash";
import { UndoLeftIcon } from "@solar-icons/react/linear/undo-left";
import { UploadIcon } from "@solar-icons/react/linear/upload";

// Every button leads with an icon (10-interface.md section 5). A form's submit and a
// confirmation's button take their label from the caller, so their icon follows the label's
// verb: one table here, so "Save" or "Delete" looks the same on every form and dialog.
const verbIcons: Record<string, SolarIcon> = {
  add: AddCircleIcon,
  new: AddCircleIcon,
  create: AddCircleIcon,
  save: DisketteIcon,
  set: KeyIcon,
  change: PenIcon,
  edit: PenIcon,
  delete: TrashBinTrashIcon,
  remove: TrashBinTrashIcon,
  discard: TrashBinTrashIcon,
  clear: CloseCircleIcon,
  reject: CloseCircleIcon,
  cancel: CloseCircleIcon,
  revoke: CloseCircleIcon,
  suspend: CloseCircleIcon,
  end: CloseCircleIcon,
  withdraw: UndoLeftIcon,
  return: UndoLeftIcon,
  submit: SendSquareIcon,
  send: SendSquareIcon,
  publish: SendSquareIcon,
  release: SendSquareIcon,
  reply: SendSquareIcon,
  request: SendSquareIcon,
  post: SendSquareIcon,
  upload: UploadIcon,
  sign: Logout2Icon,
  start: RestartIcon,
};

/** The icon for an action's label, from its first word; a check for any other verb. */
function actionIcon(label: string): SolarIcon {
  const verb = label.trim().split(/\s+/)[0]?.toLocaleLowerCase("en-US") ?? "";
  return verbIcons[verb] ?? CheckCircleIcon;
}

/** The leading icon of a button whose label the caller supplies. */
export function ActionIcon({ label }: { label: string }) {
  return createElement(actionIcon(label), { "aria-hidden": true });
}
