// The provisioning checklist (09-demo.md §2.2). The counts match the fixed dataset; the API test
// `DemoStoryTests.The_story_has_the_counts_of_the_provisioning_checklist` asserts them (DEMO-08).
export const checklistLines = [
  "Creating Northstar Labs: 2 companies, 6 departments",
  "Hiring 56 people with managers and reporting lines",
  "Setting up 2 shifts and 10 public holidays",
  "Recording 60 days of attendance",
  "Granting leave balances and filing 40 leave requests",
  "Adding pay structures, 6 loans and 25 expense claims",
  "Assigning 70 assets and filing 110 documents",
  "Opening 5 hiring cases and 4 exits",
  "Posting 8 announcements and 30 praise messages",
] as const;

const tick = 400;
const catchUp = 100;

/**
 * How long until the next line is done (DEMO-06): lines 1 to 8 every 400 ms; the last waits for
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
