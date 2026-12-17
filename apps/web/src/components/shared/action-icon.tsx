import { createElement } from "react";
import type { Icon as SolarIcon } from "@solar-icons/react/lib/types";
import { AddIcon } from "@solar-icons/react/linear/add";
import { CheckIcon } from "@solar-icons/react/linear/check";
import { CloseIcon } from "@solar-icons/react/linear/close";
import { DisketteIcon } from "@solar-icons/react/linear/diskette";
import { EraserIcon } from "@solar-icons/react/linear/eraser";
import { KeyIcon } from "@solar-icons/react/linear/key";
import { Logout2Icon } from "@solar-icons/react/linear/logout-2";
import { MapArrowRightIcon } from "@solar-icons/react/linear/map-arrow-right";
import { PenIcon } from "@solar-icons/react/linear/pen";
import { RestartIcon } from "@solar-icons/react/linear/restart";
import { TrashBinTrashIcon } from "@solar-icons/react/linear/trash-bin-trash";
import { UndoLeftIcon } from "@solar-icons/react/linear/undo-left";
import { UploadIcon } from "@solar-icons/react/linear/upload";

// Every button leads with an icon (10-interface.md section 5). A form's submit and a
// confirmation's button take their label from the caller, so their icon follows the label's
// verb: one table here, so "Save" or "Delete" looks the same on every form and dialog. The icons
// are the plain glyphs, never the circled or boxed ones, so "Add" is one plus everywhere.
const verbIcons: Record<string, SolarIcon> = {
  add: AddIcon,
  new: AddIcon,
  create: AddIcon,
  save: DisketteIcon,
  set: KeyIcon,
  change: PenIcon,
  edit: PenIcon,
  delete: TrashBinTrashIcon,
  remove: TrashBinTrashIcon,
  discard: TrashBinTrashIcon,
  clear: EraserIcon,
  reject: CloseIcon,
  cancel: CloseIcon,
  revoke: CloseIcon,
  suspend: CloseIcon,
  end: CloseIcon,
  withdraw: UndoLeftIcon,
  return: UndoLeftIcon,
  submit: MapArrowRightIcon,
  send: MapArrowRightIcon,
  publish: MapArrowRightIcon,
  release: MapArrowRightIcon,
  reply: MapArrowRightIcon,
  request: MapArrowRightIcon,
  post: MapArrowRightIcon,
  upload: UploadIcon,
  sign: Logout2Icon,
  start: RestartIcon,
  restart: RestartIcon,
};

/** The icon for an action's label, from its first word; a check for any other verb. */
function actionIcon(label: string): SolarIcon {
  const verb = label.trim().split(/\s+/)[0]?.toLocaleLowerCase("en-US") ?? "";
  return verbIcons[verb] ?? CheckIcon;
}

// A dialog's or a form's main button sits beside "Cancel" and reads as short as it does: the
// verb alone ("Submit", "Delete", "Save"), since the title above already names the record. The
// whole label stays the button's accessible name. A verb that says nothing alone keeps its words
// ("Mark paid", "Sign out", "Cancel invitation").
const wholeVerbs = new Set(["mark", "sign", "cancel"]);
const wholeLabels = new Set(["save draft"]);

/** The word a main button shows for its label: its verb, or the label when the verb needs it. */
export function actionWord(label: string): string {
  const text = label.trim();
  const verb = text.split(/\s+/)[0] ?? text;
  const lower = text.toLocaleLowerCase("en-US");
  return wholeVerbs.has(verb.toLocaleLowerCase("en-US")) || wholeLabels.has(lower) ? text : verb;
}

/** The leading icon of a button whose label the caller supplies. */
export function ActionIcon({ label }: { label: string }) {
  const icon = actionIcon(label);
  // The send arrow points the way the text reads.
  return createElement(icon, {
    "aria-hidden": true,
    className: icon === MapArrowRightIcon ? "rtl:rotate-180" : undefined,
  });
}
