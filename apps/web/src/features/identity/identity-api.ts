import { completePasswordReset } from "@/lib/api/generated/identity/identity";
import { ApiError } from "@/lib/api/problem";

/**
 * Completes a reset from its link. The request names the field `newPassword`, while the link
 * form, shared with invitations (whose request says `password`), names it `password`; a field
 * error is moved onto the form's name so it shows under the field.
 */
export async function completeReset(token: string, password: string): Promise<void> {
  try {
    await completePasswordReset({ token, newPassword: password });
  } catch (error) {
    throw renameErrorField(error, "newPassword", "password");
  }
}

function renameErrorField(error: unknown, from: string, to: string): unknown {
  const messages = error instanceof ApiError ? error.errors?.[from] : undefined;
  if (!(error instanceof ApiError) || messages === undefined) {
    return error;
  }
  const rest = Object.fromEntries(
    Object.entries(error.errors ?? {}).filter(([key]) => key !== from),
  );
  return new ApiError(error.status, {
    code: error.code,
    title: error.title,
    detail: error.detail,
    traceId: error.traceId,
    errors: { ...rest, [to]: messages },
  });
}
