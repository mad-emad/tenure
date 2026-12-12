import type { FieldValues, UseFormReturn } from "react-hook-form";
import { ApiError, applyProblemDetails } from "@/lib/api/problem";

/**
 * EXIT-04 and EXIT-30: a resignation is refused while another exit about the person waits, and
 * that may be a termination the person must not learn about, so the refusal names no reason.
 */
export const resignationBlocked = "You can't file a resignation right now. Contact an Admin.";

/** `applyProblemDetails`, with a resignation's conflict (409 `common.conflict`) as the form's own error. */
export function applyExitProblem<T extends FieldValues>(
  form: Pick<UseFormReturn<T>, "setError">,
  error: unknown,
  resignation: boolean,
): void {
  if (
    resignation &&
    error instanceof ApiError &&
    error.status === 409 &&
    error.code === "common.conflict"
  ) {
    form.setError("root.server", { type: "server", message: resignationBlocked });
    return;
  }
  applyProblemDetails(form, error);
}
