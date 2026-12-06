import { apiFetch } from "@/lib/api/fetcher";
import { ApiError } from "@/lib/api/problem";
import type { Session } from "@/lib/session/session";

// Interim calls to the fixed identity endpoints of 05-architecture.md API-77. WP-01 adds them to
// the contract; the integrator then replaces each with its generated function (WP-02 report,
// gap G-01). The shapes below are the ones API-77 and 04-security.md fix.

const post = (url: string, body: unknown) =>
  apiFetch<undefined>(url, { method: "POST", body: JSON.stringify(body) });

export const identityApi = {
  signIn: (body: { email: string; password: string }) => post("/api/v1/session", body),
  readSession: () => apiFetch<Session>("/api/v1/session", { method: "GET" }),
  signOut: () => apiFetch<undefined>("/api/v1/session", { method: "DELETE" }),
  requestPasswordReset: (body: { email: string }) => post("/api/v1/password-resets", body),
  completePasswordReset: async (body: { token: string; newPassword: string }) => {
    try {
      return await post("/api/v1/password-resets/complete", body);
    } catch (error) {
      throw renameErrorField(error, "newPassword", "password");
    }
  },
  previewInvitation: (body: { token: string }) =>
    apiFetch<{ displayName: string; organizationName: string }>("/api/v1/invitations/preview", {
      method: "POST",
      body: JSON.stringify(body),
    }),
  acceptInvitation: (body: { token: string; password: string }) =>
    post("/api/v1/invitations/accept", body),
  changePassword: async (body: { currentPassword: string; newPassword: string }) => {
    try {
      return await apiFetch<undefined>("/api/v1/me/password", {
        method: "PUT",
        body: JSON.stringify(body),
      });
    } catch (error) {
      throw renameErrorField(error, "newPassword", "password");
    }
  },
};

/**
 * The same error with a request field renamed to the form's field, for forms whose field name
 * differs from the request's (`newPassword` in the request, `password` in the form).
 */
export function renameErrorField(error: unknown, from: string, to: string): unknown {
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
