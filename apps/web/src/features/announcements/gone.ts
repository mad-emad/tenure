import { ApiError } from "@/lib/api/problem";

/** The standard sentence for a target that is gone or hidden (NTF-06). */
export const goneMessage = "This item no longer exists or you no longer have access to it.";

/**
 * A post the reader may no longer see (403: they left its audience) reads the same as one that
 * was deleted (404), so an old notification never hints at what is hidden (NTF-06).
 */
export function isGone(error: unknown): boolean {
  return error instanceof ApiError && (error.status === 403 || error.status === 404);
}
