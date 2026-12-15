// The provisioning checklist (09-demo.md §2.2): eight short lines of three or four words, so the
// setup screen stands about as tall as the "ready" screen after it. The counts match
// the fixed dataset; the API test
// `DemoStoryTests.The_story_has_the_counts_of_the_provisioning_checklist` asserts them (DEMO-08).
export const checklistLines = [
  "Creating 2 companies",
  "Hiring 56 people",
  "Adding 2 shifts",
  "Recording 60 attendance days",
  "Filing 40 leave requests",
  "Assigning 70 assets",
  "Opening 5 hiring cases",
  "Posting 8 announcements",
] as const;

const tick = 400;
const catchUp = 100;

/**
 * How long until the next line is done (DEMO-06): every line but the last every 400 ms; the last waits for
 * the server's answer; once it has answered, the lines still open tick every 100 ms. `null` when
 * nothing is left to tick for now.
 */
export function nextTick(done: number, answered: boolean): number | null {
  if (done >= checklistLines.length) {
    return null;
  }
  if (answered) {
    return catchUp;
  }
  return done < checklistLines.length - 1 ? tick : null;
}
