/**
 * The nine praise badge labels (02-rules/announcements-and-praise.md PRS-02), in one place, keyed
 * by the badge value in lower case. `lib` cannot import the generated model, so the praise
 * feature's test checks that every generated `PraiseBadge` has a label here.
 */
const labels = new Map<string, string>([
  ["topperformer", "Top Performer"],
  ["leadershipimpact", "Leadership Impact"],
  ["customerhero", "Customer Hero"],
  ["aboveandbeyond", "Above & Beyond"],
  ["highfive", "High Five"],
  ["leavingalegacy", "Leaving a Legacy"],
  ["teamplayer", "Team Player"],
  ["rockstarrookie", "Rockstar Rookie"],
  ["risingstar", "Rising Star"],
]);

/**
 * The label of a badge value as the wire spells it: camelCase in responses, PascalCase in stored
 * notification display values. An unknown value comes back as it is.
 */
export function praiseBadgeLabel(value: string): string {
  return labels.get(value.toLowerCase()) ?? value;
}
