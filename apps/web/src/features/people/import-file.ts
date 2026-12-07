import { ApiError, problemMessage } from "@/lib/api/problem";

// The refusals of employee import (02-rules/people.md PPL-51). The workbook's own checks are the
// `xlsx` kind of the shared file rules.

/** A refused import: each row error as "row 4: Work email: …" (PPL-51), or the problem's message. */
export function importProblems(error: unknown): string[] {
  if (error instanceof ApiError && error.errors !== undefined) {
    return Object.entries(error.errors).flatMap(([key, messages]) =>
      messages.map((message) => `${key}: ${message}`),
    );
  }
  return [problemMessage(error)];
}
