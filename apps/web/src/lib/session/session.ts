// The session of 05-architecture.md API-75, as `GET /api/v1/session` returns it.
//
// Interim: WP-01 adds the session endpoint to the contract. Until its generated type exists,
// this mirrors API-75 field for field; the integrator replaces it with the generated type
// (WP-02 report, gap G-02). Nothing else in the web app declares an API type by hand.
export type DemoPerson = "hrAdmin" | "teamLead" | "contributor";

export type Capabilities = {
  isAdmin: boolean;
  isManager: boolean;
  hasCompensationPermission: boolean;
  hasFeedbackRequests: boolean;
};

export type Session = {
  user: {
    id: string;
    employeeId: string;
    displayName: string;
    email: string;
    pictureUrl: string | null;
  };
  organization: {
    name: string;
    logoUrl: string | null;
    timeZone: string;
    currency: string;
    isDemo: boolean;
    demoEndsAt: string | null;
    demoPerson: DemoPerson | null;
  };
  capabilities: Capabilities;
};
