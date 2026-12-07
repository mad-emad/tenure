import { ApiError, problemMessage } from "@/lib/api/problem";

// The workbook checks of employee import (02-rules/people.md PPL-50, PPL-51), made in the browser
// only so the Admin learns early; the API checks the size again and decides the type from content.

const maxBytes = 2 * 1024 * 1024;

export const xlsxType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

/** Why a file cannot be imported, or null when it may be. */
export function workbookProblem(file: { name: string; size: number }): string | null {
  if (!file.name.toLowerCase().endsWith(".xlsx")) {
    return `${file.name} is not an Excel workbook (.xlsx).`;
  }
  return file.size > maxBytes ? `${file.name} is larger than 2 MB.` : null;
}

/** A refused import: each row error as "row 4: Work email: …" (PPL-51), or the problem's message. */
export function importProblems(error: unknown): string[] {
  if (error instanceof ApiError && error.errors !== undefined) {
    return Object.entries(error.errors).flatMap(([key, messages]) =>
      messages.map((message) => `${key}: ${message}`),
    );
  }
  return [problemMessage(error)];
}
