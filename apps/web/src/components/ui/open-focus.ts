// Where the focus goes when a dialog, a drawer or a popover opens: one rule for all of them.
//
// With a keyboard at hand they open ready to type, the focus in their first field, so a search
// narrows and a form fills with no click in between. A touch screen has only its on-screen
// keyboard, and a focused field brings that up over a list or a form nobody has read yet; there
// the focus goes to the frame itself and the keyboard waits for a tap on a field.

/**
 * A mouse or a trackpad as the main pointer, which is as near as a browser comes to saying that a
 * keyboard is at hand: true of a laptop, a desktop and a tablet in its keyboard case.
 */
const hasKeyboard = () => window.matchMedia("(hover: hover) and (pointer: fine)").matches;

// What a form is filled through: its text fields and the buttons that open a list or a calendar.
const fields = [
  'input:not([type="hidden"])',
  "textarea",
  "select",
  'button[role="combobox"]',
  "button[aria-haspopup]",
].join(", ");

const usable = (field: HTMLElement) =>
  !field.matches(':disabled, [readonly], [aria-hidden="true"], [tabindex="-1"]');

// The first field of the frame, when it shows as the frame opens: a field far down a long body
// (the comment box under a record) would pull the body's scroll to it.
function firstField(frame: HTMLElement) {
  const field = [...frame.querySelectorAll<HTMLElement>(fields)].find(usable);
  if (field === undefined) {
    return null;
  }
  return field.getBoundingClientRect().bottom <= frame.getBoundingClientRect().bottom
    ? field
    : null;
}

/** Puts the focus on the opening frame itself, so nothing inside is lit and no keyboard comes up. */
function focusFrame(event: Event) {
  if (event.defaultPrevented) {
    return;
  }
  event.preventDefault();
  if (event.currentTarget instanceof HTMLElement) {
    event.currentTarget.focus();
  }
}

/**
 * The opening focus of a dialog or a sheet: its first field with a keyboard at hand, its frame on
 * a touch screen or when it has no field. Tab goes on from either. A caller that places the focus
 * itself (a confirmation's "Cancel") prevents the default first and is left alone.
 */
export function focusOnOpen(event: Event) {
  if (event.defaultPrevented) {
    return;
  }
  const frame = event.currentTarget;
  const field = frame instanceof HTMLElement && hasKeyboard() ? firstField(frame) : null;
  if (field === null) {
    focusFrame(event);
    return;
  }
  event.preventDefault();
  field.focus();
}

/**
 * The opening focus of a popover: with a keyboard its first control, as the primitive places it
 * (a list's search, a calendar's day); on a touch screen the popover's frame.
 */
export function focusPopoverOnOpen(event: Event) {
  if (!hasKeyboard()) {
    focusFrame(event);
  }
}
