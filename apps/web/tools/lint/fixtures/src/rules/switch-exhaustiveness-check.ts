// expect: typescript(switch-exhaustiveness-check)
type Status = "draft" | "active" | "closed";

export function label(status: Status): string {
  switch (status) {
    case "draft":
      return "Draft";
    case "active":
      return "Active";
  }
  return "Unknown";
}
