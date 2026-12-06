import { apiFetch } from "@/lib/api/fetcher";
import type { SetupValues } from "./schemas";

// Interim calls to the setup endpoints of 05-architecture.md API-77 (`08-self-hosting.md` §6.2).
// WP-01 adds them to the contract; the integrator then swaps in the generated functions (WP-02
// report, gap G-01).
export const setupApi = {
  checkCode: (code: string) =>
    apiFetch<undefined>("/api/v1/setup/code-check", {
      method: "POST",
      body: JSON.stringify({ code }),
    }),
  complete: (code: string, values: SetupValues) =>
    apiFetch<undefined>("/api/v1/setup", {
      method: "POST",
      body: JSON.stringify({
        code,
        organizationName: values.organizationName,
        timeZone: values.timeZone,
        currency: values.currency,
        companyName: values.companyName,
        fullName: values.fullName,
        email: values.email,
        password: values.password,
      }),
    }),
};
