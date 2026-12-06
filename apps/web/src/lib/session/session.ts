import type { SessionResponse } from "@/lib/api/contract";

/** The session of 05-architecture.md API-75, as `GET /api/v1/session` returns it. */
export type Session = SessionResponse;

export type Capabilities = Session["capabilities"];
