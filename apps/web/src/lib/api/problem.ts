import type { FieldPath, FieldValues, UseFormReturn } from "react-hook-form";
import type { ProblemDetails, ProblemReference } from "@/lib/api/generated/model";

// What `apiFetch` throws for every failed request (05-architecture.md API-73). The body is the
// contract's `ProblemDetails` (§3.5), partial because a proxy or a crashed API may send none.
export class ApiError extends Error {
  readonly status: number;
  readonly code: string | undefined;
  readonly title: string | undefined;
  readonly detail: string | undefined;
  readonly errors: Record<string, string[]> | undefined;
  readonly traceId: string | undefined;
  readonly field: string | undefined;
  readonly references: ProblemReference[] | undefined;

  constructor(status: number, problem: Partial<ProblemDetails>) {
    super(problem.title ?? `Request failed with status ${status}`);
    this.name = "ApiError";
    this.status = status;
    this.code = problem.code;
    this.title = problem.title;
    this.detail = problem.detail;
    this.errors = problem.errors;
    this.traceId = problem.traceId;
    this.field = problem.field;
    this.references = problem.references;
  }
}

export function refreshOnStateChanged(error: unknown, refresh: () => Promise<unknown>): void {
  if (error instanceof ApiError && error.status === 409 && error.code === "common.state_changed") {
    void refresh();
  }
}

/** A JSON path of the API (`items[0].amount`) as a form path (`items.0.amount`), WEB-26. */
export function toFormPath(jsonPath: string): string {
  return jsonPath.replace(/\[(\d+)\]/g, ".$1").replace(/^\$\.?/, "");
}

/**
 * Puts a failed submit's problem on the form (05-architecture.md WEB-26): field errors on their
 * fields, a conflict or module code on the field it names, a mapped module code on its field,
 * anything else as the form's own error. An error that is not an `ApiError` is thrown again for
 * the boundary.
 */
export function applyProblemDetails<T extends FieldValues>(
  form: Pick<UseFormReturn<T>, "setError">,
  error: unknown,
  codeToField: Record<string, FieldPath<T>> = {},
): void {
  if (!(error instanceof ApiError)) {
    throw error;
  }
  const setField = (path: string, message: string, shouldFocus: boolean) => {
    if (path === "") {
      form.setError("root.server", { type: "server", message });
      return;
    }
    // oxlint-disable-next-line typescript/no-unsafe-type-assertion -- API-20 keeps the API's keys equal to the form's paths
    form.setError(path as FieldPath<T>, { type: "server", message }, { shouldFocus });
  };
  const code = error.code ?? "";
  if (applyFieldErrors(error, setField)) {
    return;
  }
  const title = error.title ?? error.detail ?? "";
  // A conflict names its taken field (X-44); a module rule may name its field too (ATT-51).
  if (error.field !== undefined && error.field !== "") {
    setField(error.field, title, true);
    return;
  }
  const mapped = codeToField[code];
  if (mapped !== undefined) {
    setField(mapped, title, true);
    return;
  }
  form.setError("root.server", { type: "server", message: problemMessage(error) });
}

// Field errors of `common.validation_failed` and `common.invalid_reference`; false when none apply.
function applyFieldErrors(
  error: ApiError,
  setField: (path: string, message: string, shouldFocus: boolean) => void,
): boolean {
  if (error.code !== "common.validation_failed" && error.code !== "common.invalid_reference") {
    return false;
  }
  const entries = Object.entries(error.errors ?? {}).filter(([, messages]) => messages.length > 0);
  entries.forEach(([path, messages], index) => {
    setField(toFormPath(path), messages.join(" "), index === 0);
  });
  return entries.length > 0;
}

const irregular: Record<string, [string, string]> = {
  Employee: ["person", "people"],
  Person: ["person", "people"],
};

function nounFor(entityType: string, count: number): string {
  const known = irregular[entityType];
  if (known !== undefined) {
    return count === 1 ? known[0] : known[1];
  }
  const words = entityType.replace(/([a-z0-9])([A-Z])/g, "$1 $2").toLowerCase();
  if (count === 1) {
    return words;
  }
  // "policy" becomes "policies", but "holiday" becomes "holidays": only a consonant before the y.
  return /[^aeiou]y$/.test(words) ? `${words.slice(0, -1)}ies` : `${words}s`;
}

/**
 * The sentence to show for a failed request: for `common.in_use` the sentence of X-32 built from
 * `references` ("This department is used by 3 people."), otherwise the detail or the title.
 */
export function problemMessage(error: unknown, recordName = "item"): string {
  if (!(error instanceof ApiError)) {
    return "Something went wrong. Try again.";
  }
  if (
    error.code === "common.in_use" &&
    error.references !== undefined &&
    error.references.length > 0
  ) {
    const parts = error.references.map(
      (ref) => `${String(ref.count)} ${nounFor(ref.entityType, ref.count)}`,
    );
    const list =
      parts.length === 1
        ? parts.join("")
        : `${parts.slice(0, -1).join(", ")} and ${parts.at(-1) ?? ""}`;
    return `This ${recordName} is used by ${list}.`;
  }
  return error.detail ?? error.title ?? "Something went wrong. Try again.";
}
