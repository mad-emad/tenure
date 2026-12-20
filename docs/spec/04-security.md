# 04 Security

This chapter specifies how Tenure keeps people out of data that is not theirs: authentication and sessions, isolation between organizations, authorization, what each response may expose, files and user input, secrets, transport, and the audit trail. It is normative for every change that adds an endpoint, an entity, a page guard or a background job. Read it in full before writing any of those; read sections 3 and 4 again before adding a module.

Requirement IDs: `SEC` for authentication, sessions, secrets, transport, input and audit; `ISO` for isolation between organizations; `AUTHZ` for authorization and data exposure. IDs are stable and never reused.

Chapters this one relies on and does not restate:

- [`01-product.md`](01-product.md): the access concept (Employee and Admin, the derived manager, the areas Me, My team and Organization) and the module list.
- [`02-rules/`](02-rules/): the business rules per module, including every state machine that an approval moves.
- [`03-data-model.md`](03-data-model.md): entities, columns and constraints, including the organization id on every tenant-owned table and the cascade from the organization.
- [`05-architecture.md`](05-architecture.md): project layout, the endpoint and handler shape, the error model (ProblemDetails, error codes), the API contract and the generated client.
- [`06-tooling.md`](06-tooling.md): analyzers, the banned-symbol list, lint rules and git hooks.
- [`07-testing.md`](07-testing.md): test tools, fixtures and speed budgets. The security tests named here are part of that suite.
- [`08-self-hosting.md`](08-self-hosting.md): configuration names, Compose, first-run behaviour of the web app, storage paths, SMTP.
- [`09-demo.md`](09-demo.md): provisioning, the three demo people, the demo bar, demo limits and cleanup.

Where this chapter names a configuration key, a route or an error code, the owning chapter may adjust the spelling; the behaviour fixed here does not change.

## 1. Threat model

### 1.1 The fact that shapes everything

On the hosted demo every visitor becomes, within seconds and without signing up, an **Admin who holds the compensation permission** in a demo organization of their own. Any check of the form "an Admin may do this" that does not also confine the Admin to their own organization is therefore open to every person on the internet. Isolation between organizations cannot rest on roles, on the interface, or on each handler remembering a check: it is enforced by construction (section 3) and proven by tests that run against every endpoint.

### 1.2 Actors

| Actor | Who | What they control | What they must never be able to do |
|---|---|---|---|
| Visitor | Anyone on the internet, not signed in. | Any HTTP request to the public origin. | Read or change any organization's data. Learn whether an email address has an account. Use Tenure to send email or store files. Create more demo organizations than the limits allow, or create an organization on a self-hosted instance without the setup code. Sign in as anyone without that person's password. |
| Demo visitor | A visitor who started a demo. Signed in as one of the three demo people of their own demo organization, one of whom is an Admin with the compensation permission. | Everything an Admin controls, inside one demo organization, for 4 hours. | Reach any other organization by any id, in a route or in a body. Send email. Upload a file. Set a password, sign in with a password, or reset one. Keep using the organization after it expires. Exceed the demo limits of [`09-demo.md`](09-demo.md). |
| Employee | A person with an Employee account. | Their own session. | Read another person's private profile or pay. Act as another person (file, edit or withdraw a request on someone else's behalf). Decide any request, their own included. Change their own employment, pay, account kind, status or sign-in email. Reach an Organization-area endpoint. |
| Manager | Any person, Employee or Admin, with at least one direct report. Not a role. | Decisions on their direct reports' leave requests, attendance corrections and expense claims. | Decide a request of someone who is not their direct report (including a report of a report). Decide their own request. See a report's private profile or pay because they manage them. |
| Admin | A person with an Admin account. Also an employee with their own requests. | Everything in their own organization except what is listed in the next column. | See other people's pay without the compensation permission. Decide their own request. Change their own pay, balance or attendance directly. Choose another person's password. Remove, demote, suspend or end the employment of the last Admin. Change or delete an audit entry. |
| Holder of the compensation permission | An Admin who holds it. The first Admin of an organization holds it automatically. | Pay structures and payslip previews of everyone in the organization. | Change their own pay. |
| Operator | The person who runs a self-hosted instance, or the owner of the hosted demo. | Environment variables, the database, the volumes, the container logs. | Find a secret in the repository, in an image layer or in a log line, other than the one-time setup code the API prints while no organization exists. |

The operator is trusted with the instance. Nothing in this chapter defends against someone who controls the database or the environment.

### 1.3 Trust boundaries

1. **The browser and the public origin.** Everything from the browser is untrusted: ids, bodies, headers, cookies other than the session cookie the server issued and validates.
2. **The web container and the API.** The browser talks only to the web container; the web container forwards `/api/*` to the API on a private network. The API has no public address. The web container holds no credentials and makes no decision about access (AUTHZ-25).
3. **The API and the database.** The API is the only component that reads or writes data, sends mail or touches stored files.
4. **Shared networks on the hosted host.** Other workloads may share a network with the API (to reach the shared database). They are untrusted; the API trusts forwarded client-address headers only from its own web container (SEC-61).

## 2. Authentication and sessions

### 2.1 Sign-in

Sign-in is email and password only. There is no social or single sign-on provider, and no code, page, package or configuration key for one may be added.

- **SEC-01** Email addresses are normalized (trimmed, then upper-cased with the invariant culture, as ASP.NET Core Identity does) before every comparison and lookup. A normalized email is unique within its organization, enforced by a unique index (03 DM-35). Password sign-in looks only in the one non-demo organization of the installation (03 DM-31), so the lookup is still unambiguous; it is the one place that looks a user up before an organization is known, so it uses the filter bypass allowed by ISO-11.
- **SEC-02** `POST /api/v1/session` with `{ email, password }` succeeds only when all of these hold: the user exists in the non-demo organization (SEC-01), so a demo person's address never matches; the user has a password; the user is not locked out; the password verifies; the account may sign in (SEC-13). On success it issues the session cookie (SEC-08), records a sign-in event (SEC-81) and answers `204`. After the allow-listed lookup the handler enters the account's organization (ISO-05), so a failed attempt on a known account (the lockout counter of SEC-05) and a successful sign-in both save inside that account's organization.
- **SEC-03** Every failure caused by an unknown email, a missing password, a demo organization, a lockout or a wrong password answers `401` with the same ProblemDetails body (code `identity.invalid_credentials`, detail "The email or password is incorrect."). Nothing in the status, body, headers or cookies distinguishes these cases. When the email is unknown or has no password, the handler still runs one password-hash verification against a fixed dummy hash, so the response time does not reveal whether the account exists.
- **SEC-04** When the password verifies but the account may not sign in (access suspended, or employment ended), the answer is `403` with code `identity.access_suspended` or `identity.employment_ended`. This is shown only to someone who knows the password, so it discloses nothing to a guesser.
- **SEC-05** Lockout uses Identity's built-in counter: 5 consecutive failed password attempts lock the account for 15 minutes. A successful sign-in resets the counter. A completed password reset (SEC-24) also clears the lockout. The rate limits of SEC-30 apply in addition, per client address.
- **SEC-06** There is no endpoint that tells a caller whether an email and password pair is valid without signing in, and no endpoint that asks a signed-in user for their password before a destructive action. Destructive actions are protected by authorization on the server; the confirmation dialog in the interface is a usability guard only ([`10-interface.md`](10-interface.md)).

### 2.2 The session

Tenure uses the ASP.NET Core Identity application cookie. There is no JWT, no access or refresh token, no token endpoint, no token middleware and no session table.

- **SEC-07** Identity is configured with the core user store only. Account kinds (Employee, Admin) and the compensation permission are columns on the user, not Identity roles or claims tables.
- **SEC-08** The session cookie has these attributes:

  | Attribute | Value |
  |---|---|
  | Name | `__Host-tenure_session` when the public URL is `https`; `tenure_session` when it is `http` (development on `localhost`, where the `__Host-` prefix is not allowed) |
  | `HttpOnly` | always |
  | `Secure` | when the public URL is `https` |
  | `SameSite` | `Lax` |
  | `Path` | `/` |
  | `Domain` | not set (host-only) |
  | Lifetime | 8 hours, sliding (renewed when more than half has elapsed); a demo session instead expires 24 hours after the organization's expiry time and does not slide (SEC-42) |
  | Persistence | persistent cookie; there is no "remember me" choice |

  The `Secure` flag and the prefix are decided from the scheme of the configured public URL, never from request headers. A self-hosted instance served over plain `http` on an address other than `localhost` logs one warning at start saying that sessions need `https` ([`08-self-hosting.md`](08-self-hosting.md)).
- **SEC-09** The cookie carries only the user id, the organization id and the user's security stamp. Account kind, compensation permission, the derived manager status and every other access fact are loaded fresh on each request (SEC-10) and are never read from the cookie, so a change takes effect on the next request.
- **SEC-10** **Every authenticated request is validated against the database**, through the cookie handler's principal-validation event. Identity's default 30-minute security-stamp interval is not used. The handler first sets the tenant context to the organization named by the cookie (the cookie is encrypted and signed by the server, so the value is trustworthy); then one query through the ordinary tenant filter, with no bypass, loads the user's security stamp, account kind, compensation permission, account state, employment end date, the organization's time zone, demo flag and expiry. The session is rejected, the cookie is deleted and the request answers `401` when any of these holds: the user is not found in that organization; the stamp differs from the cookie's; the account may not sign in (SEC-13); the organization is a demo organization whose expiry has passed, or the ticket carries the demo marker and its organization no longer exists (code `demo.expired` in both cases, so the web app can show "This demo has ended"). On `GET /api/v1/instance`, `GET`/`POST /api/v1/demo`, `POST /api/v1/demo/start-over` and `DELETE /api/v1/session`, an expired demo cookie is treated as absent and cleared; it is not an error. On the anonymous identity endpoints (`POST /api/v1/session`, `POST /api/v1/password-resets`, `POST /api/v1/password-resets/complete`, `POST /api/v1/invitations/preview`, `POST /api/v1/invitations/accept`) a session cookie is not validated: the request is handled as anonymous, the tenant context stays empty, and the cookie is left as it is; a successful sign-in replaces it (SEC-08). These endpoints therefore answer the same with or without a session. Otherwise the loaded values become the request's current user, and the tenant context stays fixed for the rest of the request (ISO-05). This replaces any per-handler check of account state.
- **SEC-11** The data-protection key ring that protects the cookie is stored in the database (a global table, on the allow-list of ISO-04), under the fixed application name `Tenure`, so a redeploy or a restart does not sign anyone out.
- **SEC-12** The session ends at once (the user's security stamp is rotated in the same transaction as the change) on each of these events. "At once" means the next request carrying an older cookie fails SEC-10.

  | Event | Whose sessions end | Notes |
  |---|---|---|
  | Sign-out (`DELETE /api/v1/session`, `204`) | the user's, on every device | The response also deletes the cookie. Sign-out on one device signs the user out everywhere; there is no per-device session list. |
  | Own password change | the user's other sessions | The current session gets a fresh cookie in the same response. |
  | Password reset completed | the user's | |
  | Access suspended | the user's | Restoring access does not need a rotation. |
  | Employment ended (the end date has passed) | the user's | SEC-13 refuses the session as soon as the date passes, in the organization's time zone; no job is involved ([`02-rules/exits.md`](02-rules/exits.md) EXIT-22). |
  | Account kind changed (either direction) | the user's | |
  | Compensation permission granted or revoked | the user's | |
  | Sign-in email changed by an Admin | the user's | |
  | Demo organization expired | everyone's in it | Enforced by SEC-10 on every request; cleanup may run later. |

- **SEC-13** An account **may sign in** when its state is Active, its access is not suspended, and its employment end date, if any, is today or later in the organization's time zone. Invited accounts have no password and cannot sign in. Ended accounts cannot sign in. The lifecycle itself (Invited, Active, Ended; suspend and restore) is owned by [`02-rules/`](02-rules/) for people; this chapter only reads it.
- **SEC-14** The web app clears its whole client-side data cache on sign-out, on a demo person switch, and whenever a call answers `401`, so data of one user is never shown to the next user of the same browser. When a tab regains focus the web app re-reads the session (AUTHZ-24) and reloads if the user has changed. There is no service worker and no offline cache.

### 2.3 Passwords

- **SEC-15** A password is 10 to 128 characters long. There are no composition rules (no required digit, case or symbol). A password equal to the user's own email address, compared case-insensitively, is refused. Identity's options are set accordingly (`RequiredLength = 10`, every `Require*` flag off, `RequiredUniqueChars = 1`); the 128 limit is a data annotation on every request field that carries a password.
- **SEC-16** Passwords are hashed with Identity's default password hasher. Nothing else stores, logs or returns a password or a hash.
- **SEC-17** **An Admin never sets another person's password.** No endpoint accepts a password for a user other than the caller, except the token-bearing completion endpoints of SEC-24 and first-run setup (SEC-33), where the person choosing the password is the one who will use it. An Admin issues an invitation link or a reset link instead (SEC-20 to SEC-22).
- **SEC-18** A signed-in user changes their own password through the `me/password` endpoint of [`05-architecture.md`](05-architecture.md) with `{ currentPassword, newPassword }`. The current password must verify; a wrong one counts toward lockout (SEC-05). Not available to users of a demo organization (SEC-40).

### 2.4 Invitation and reset tokens

- **SEC-19** An account token is 32 bytes from a cryptographically secure generator, encoded as base64url (43 characters). Only its SHA-256 hash is stored, in a tenant-owned `account_tokens` table with: the user, the purpose (`invitation` or `password_reset`), the hash (unique), the expiry instant, the used instant, the revoked instant (`revoked_at`), and the issuing actor ([`03-data-model.md`](03-data-model.md)). Identity's own token providers are not used, because their tokens are not single-use.

  | Purpose | Lifetime | Issued by | Valid for an account that is |
  |---|---|---|---|
  | `invitation` | 7 days | an Admin (SEC-20) | Invited |
  | `password_reset` | 1 hour | an Admin (SEC-21), the anonymous reset request (SEC-23), or the recovery command (SEC-35) | Active, not suspended, with a password |

- **SEC-20** An Admin issues or re-issues an invitation for an Invited person (`POST /api/v1/employees/{id}/invitation`). Issuing a token revokes (sets `revoked_at` on) every earlier open token of the same purpose for that user instead of deleting it, so only the newest link works.
- **SEC-21** An Admin issues a password-reset link for an Active person (`POST /api/v1/employees/{id}/password-reset-link`), same replacement rule.
- **SEC-22** **Delivery.** The issuing response is always `200`. When SMTP is configured, the API emails the link to the address stored on the user, built from the configured public URL, and the response is `{ "delivery": "email" }` with no link in it. When SMTP is not configured, the response is `{ "delivery": "link", "link": …, "expiresAt": … }`, shown once to the Admin who asked, to copy and pass on; it cannot be retrieved again because only the hash is stored. A demo organization never sends email (SEC-43). The link has the form `{publicUrl}/activate#token={token}` or `{publicUrl}/reset-password#token={token}`: the token sits in the fragment, so it never reaches a server log, a proxy or a `Referer` header. The page reads it from the fragment and posts it in the body.
- **SEC-23** `POST /api/v1/password-resets` with `{ email }` (anonymous) always answers `202` with the same empty body, whatever the email. When the email belongs to an Active, not suspended user with a password in the non-demo organization (SEC-01), and SMTP is configured, the API issues a token and queues the email; the queueing happens after the response is formed, through an in-process queue consumed by a hosted service, so the response time does not depend on whether the account exists. Without SMTP nothing is issued, and the page shows the fixed text of [`08-self-hosting.md`](08-self-hosting.md) HOST-75. At most 3 reset emails per user per hour are sent; further requests are accepted and dropped silently.
- **SEC-24** **Completion.** `POST /api/v1/password-resets/complete` with `{ token, newPassword }` and `POST /api/v1/invitations/accept` with `{ token, password }` (both anonymous) hash the token, look it up by hash (filter bypass on the allow-list of ISO-11, since no organization is known yet), and in one transaction check that the token exists, has the right purpose, is not used, is not revoked, is not expired, and that the account is in the state the purpose needs (SEC-19 table); then set the password, mark the token used, rotate the security stamp, clear the lockout, and for an invitation move the account from Invited to Active. Any failed check answers `400` with code `identity.link_invalid` and one generic message ("This link is no longer valid. Ask your administrator for a new one."), whichever check failed. Neither endpoint signs the user in; the page sends them to sign-in.
- **SEC-25** Identity's daily task (`IdentityDailyTask`, an `IDailyTask`) deletes token rows that are used, revoked or expired.
- **SEC-26** An Invited account cannot use the anonymous reset flow (it has no password, SEC-23), and an Ended or suspended account cannot complete one (SEC-24). Cancelling an invitation removes the person and with them their tokens.
- **SEC-87** **Invitation preview** (D70). `POST /api/v1/invitations/preview` (anonymous) with `{ "token" }` lets the activation page show the person's name and the organization's name before the password is set. It hashes the token, looks it up by hash (ISO-11), runs the same checks as acceptance (SEC-24: exists, purpose `invitation`, not used, not revoked, not expired, account Invited), enters that organization (ISO-05) and answers `200 { "displayName", "organizationName" }`. It changes nothing: the token stays open. Any failed check answers `400` with code `identity.link_invalid` and the generic message of SEC-24; a token of a demo organization is refused as acceptance is (SEC-40, SEC-41). It shares the rate limit of invitation acceptance (SEC-30). The response carries nothing else about the person or the organization.

### 2.5 Cross-site request defence

- **SEC-27** The cookie's `SameSite=Lax` attribute is the first defence. The second is one endpoint filter, applied to every `/api` endpoint, anonymous ones included (a forged sign-in is also an attack), for the methods `POST`, `PUT`, `PATCH` and `DELETE`:
  - If the request has a `Sec-Fetch-Site` header, it must be `same-origin`. `same-site` is refused too, because other applications may run on sibling subdomains of the same site.
  - Otherwise, if it has an `Origin` header, the origin must equal the origin of the configured public URL.
  - Otherwise (no browser sent the request) it passes; such a client carries no victim's cookie.
  - A refused request answers `403` with code `common.cross_site_request`.
- **SEC-28** There are no antiforgery tokens, no CORS policy (SEC-60) and no `GET` endpoint that changes data.

### 2.6 Rate limits on anonymous routes

- **SEC-29** Rate limiting uses ASP.NET Core's built-in rate limiter, partitioned by the client address of SEC-61. Rejections answer `429` with a `Retry-After` header and code `common.rate_limited`.
- **SEC-30** Limits:

  | Route | Limit per client address | Extra limit |
  |---|---|---|
  | Sign-in | 10 per minute | lockout per account (SEC-05) |
  | Password-reset request | 5 per hour | 3 emails per user per hour (SEC-23) |
  | Password-reset completion, invitation preview and acceptance | 10 per minute | |
  | First-run setup (code check and submit) | 10 per minute | |
  | Demo start | 3 new demo organizations per hour | the global cap and concurrency limit of [`09-demo.md`](09-demo.md) |

  Authenticated routes have no general rate limit on a self-hosted instance. The per-organization write limit inside demo organizations is specified in [`09-demo.md`](09-demo.md).

### 2.7 First-run setup

- **SEC-31** First-run setup exists only when the demo is disabled **and** no non-demo organization exists. In every other case its endpoints answer `404`. (Setup stays closed while the demo is enabled even when no organization exists; a self-hoster who wants both completes setup before enabling the demo.)
- **SEC-32** **The setup code.** If the configuration provides one, it must be at least 16 characters, or the API refuses to start, naming the key. Otherwise the API generates a code at start while setup is available: 100 random bits written as 20 characters of Crockford base32 in five groups of four. It is kept in memory only, written once to the API log at `Warning` level with a line that says what it is for, and replaced by a new one on every restart. It is the only secret Tenure ever logs. Codes are compared in constant time.
- **SEC-33** `POST /api/v1/setup` (anonymous) takes the setup code, the organization's name, time zone and currency, and the first Admin's name, email and password (SEC-15). In one transaction, which first takes a database advisory lock with a fixed key and then re-checks that no non-demo organization exists, it creates, through the `IOrganizationFactory` of [`05-architecture.md`](05-architecture.md), the organization, its first company, the default shift "Standard" and the first Admin, who is Active and holds the compensation permission, and signs them in. A wrong code answers `403` with code `setup.invalid_code`. After success the code is discarded and SEC-31 makes setup unreachable.
- **SEC-34** `GET /api/v1/instance` (anonymous) answers `{ setupRequired, demoEnabled, demoLifetimeHours }` and nothing else, so the web app can send the first visitor to the setup page or the demo ([`08-self-hosting.md`](08-self-hosting.md)). `POST /api/v1/setup/code-check` (anonymous) with `{ code }` answers `204` when the code is correct and `403` with code `setup.invalid_code` otherwise, compared in constant time (SEC-32); it changes nothing, sits behind the setup rate limit of SEC-30, and answers `404` whenever SEC-31 closes setup.
- **SEC-35** **Recovery.** The API image carries one console command that prints a one-time password-reset link (SEC-19, 1 hour) for a given email to standard output, for an operator whose only Admin is locked out and who has no SMTP. It needs shell access to the container, logs nothing else, and writes an audit event with the system as actor (SEC-82). The command's name and usage are in [`08-self-hosting.md`](08-self-hosting.md).

### 2.8 Demo sessions

The demo flow, the three demo people and the demo bar are specified in [`09-demo.md`](09-demo.md). These are its security requirements.

- **SEC-36** There is no demo-specific authentication scheme. A demo session is the ordinary session cookie of SEC-08, issued by the server for one of the three demo people.
- **SEC-37** Demo people are ordinary users of the demo organization. The ids of the three of them are stored on the organization row when it is provisioned; the server reads them from there and never from the client.
- **SEC-38** The provisioning endpoint (`POST /api/v1/demo`, anonymous, behind the limits of SEC-30) sets the session for the HR Admin demo person when it answers. Choosing a card on the "ready" screen calls the switch endpoint.
- **SEC-39** The switch endpoint (`POST /api/v1/demo/switch`, body `{ "person": "hrAdmin" | "teamLead" | "contributor" }`) requires the `DemoOrganization` policy (AUTHZ-03); called outside a demo organization it answers `403` with code `demo.only`. The body names which of the three demo people to become, by a fixed role name, never by a user id; the server takes the target user id from the organization row and issues a new session cookie for that user. Authorization stays real: after a switch the session is the other person, with that person's access. There is no "view as" flag anywhere.
- **SEC-40** Demo people have no password hash. Password sign-in, the anonymous reset request, reset completion, invitation preview and acceptance, and own password change are refused for users of a demo organization (a change to a demo person's sign-in email is refused by AUTHZ-21). Sign-in and the reset request give their normal indistinguishable answers (SEC-03, SEC-23); the others answer `403` with code `demo.feature_disabled`.
- **SEC-41** In a demo organization an Admin can still invite a person or issue a reset link, and is shown the link to copy, as in any instance without SMTP (SEC-22). Opening such a link shows a page explaining that passwords are not set in the demo, and the completion endpoints refuse it (SEC-40). This is decision D62.
- **SEC-42** A demo session cookie and its ticket expire 24 hours after the organization's expiry time and do not slide; the ticket carries a demo marker. SEC-10 refuses it from the expiry onwards with `401 demo.expired`, also when the organization has already been deleted (a ticket with the demo marker whose organization no longer exists).
- **SEC-43** A demo organization never sends email, whatever the SMTP configuration, and never accepts an uploaded file (SEC-53). Both are decided by the organization's own demo flag, read on the server, never by a global switch or by anything the client sends.

## 3. Isolation between organizations

A user belongs to exactly one organization, and every request acts inside that organization and nowhere else. The mechanism is three pieces of code that no handler can forget (a tenant context filled from the session, a query filter applied to every tenant-owned type by convention, and a save interceptor), a rule for ids that arrive in requests, a short named list of places allowed to bypass the filter, and three tests that fail when any of it is missing.

### 3.1 Where the organization comes from

- **ISO-01** The organization of a request comes only from the validated session (SEC-10). No route, query string, header or body carries an organization id, in the API or in the web app's URLs. A user has exactly one, non-null organization id.
- **ISO-02** No request record and no endpoint parameter has a member named `organizationId` (any casing). The source test (ISO-17) fails on one.
- **ISO-03** **Self-service endpoints take no person id.** Checking in or out, filing or withdrawing one's own leave request, attendance correction, expense claim, loan request or resignation, editing one's own profile fields, reading one's own records, and marking one's own notifications read all act on the caller. Their request records have no member that names a person (`employeeId`, `userId`, `personId` or similar). Actions that target another person are separate endpoints under the Admin or approval rules of section 4, with the person in the route.
- **ISO-04** **Global types.** Every entity type is tenant-owned (ISO-06) except these, which are global: the organization itself, the data-protection key ring (SEC-11), and any table the Identity user-store context maps that the application never reads or writes (Identity's user claims, logins and tokens). The model test (ISO-16) holds this list; adding a type to it requires a change to this chapter.
- **ISO-05** **Tenant context.** A scoped `TenantContext` service holds the current organization id. For a signed-in web request it is filled once, by SEC-10, and cannot be changed afterwards. For an unauthenticated request it is empty, and an empty context matches no row, so a tenant query from an anonymous endpoint returns nothing. Three anonymous endpoints enter an organization they have just created, in the same transaction: first-run setup (SEC-33), demo start (SEC-38) and demo start-over (`POST /api/v1/demo/start-over`, [`09-demo.md`](09-demo.md)). The anonymous identity handlers enter only the organization their allow-listed lookup found (ISO-11). Their tenant context is always empty on entry, because SEC-10 does not validate a cookie on those endpoints. Provisioning always runs in a new DI scope created by `IOrganizationFactory`, so `Enter` is called once per scope even when the request already carries a context. Code that runs outside a web request (background jobs, the recovery command after its lookup) creates its own dependency-injection scope and enters exactly one organization explicitly before touching tenant data (ISO-14). Entering is a method on `TenantContext` that throws when the context is already filled. The callers of `Enter` form a closed list: session validation (SEC-10); `IOrganizationFactory` (setup, demo start and start-over, the `seed` command, `TestOrganization`); demo cleanup; the daily-task host; the email sender for each queued email (SEC-23); the recovery command after its lookup; the anonymous identity handlers after their allow-listed lookup (sign-in SEC-02, the reset-request consumer SEC-23, token completion SEC-24, invitation preview SEC-87); and `TestOrganization`'s builders. Each enters exactly the organization of the row its lookup returned, or that it has just created, once, before any write; no caller takes an organization id from the request. ISO-17 fails on any other caller. The same list is written in [`05-architecture.md`](05-architecture.md) §3.6.

### 3.2 The query filter and the save interceptor

- **ISO-06** Every tenant-owned entity, child rows included (check-ins, line items, comments, likes, files, notifications, audit events, account tokens), implements `ITenantOwned { Guid OrganizationId }` with a non-null value, and has a foreign key to the organization with `ON DELETE CASCADE` ([`03-data-model.md`](03-data-model.md)).
- **ISO-07** One model convention applies the query filter `e.OrganizationId == tenantContext.OrganizationId` to every `ITenantOwned` type. No entity configuration writes the filter by hand. Because every tenant-owned type carries the same filter, a required navigation between two of them never silently drops rows.
- **ISO-08** A save interceptor runs on every `SaveChanges`:
  - With an empty tenant context and any tenant-owned entry, it throws.
  - On an added `ITenantOwned` entry, it sets `OrganizationId` to the tenant when empty, and throws when it is set to another organization.
  - On a modified or deleted entry, it throws when the entry's original `OrganizationId` is not the tenant's, or when `OrganizationId` itself is modified.
  - On an audit event (SEC-80) that is modified or deleted, it throws.

  These throws are programming errors: they answer `500`, are logged at `Error`, and never happen on a correct path.
- **ISO-09** A row of another organization is indistinguishable from a row that does not exist: `404` with code `common.not_found`, for every role, never `403`.
- **ISO-10** Bulk operations that skip the interceptor (`ExecuteUpdate`, `ExecuteDelete`) and every raw-SQL API (`FromSql*`, `SqlQuery*`, `ExecuteSql*`) are banned symbols ([`06-tooling.md`](06-tooling.md)), allowed only in the files of ISO-11.

### 3.3 The bypass allow-list

- **ISO-11** `IgnoreQueryFilters` is a banned symbol. A bypass of the tenant filter, or a use of a symbol banned by ISO-10, is allowed only for these responsibilities, each in a file named in the source test's allow-list and marked with a suppression comment that gives the reason:

  | Responsibility | Why it cannot know the organization first |
  |---|---|
  | Sign-in lookup by normalized email (SEC-02) | The organization is what the lookup finds. |
  | Account-token lookup by hash (SEC-24, SEC-87) | Same. |
  | The recovery console command (SEC-35) | Same. |
  | Demo cleanup (delete expired demo organizations) | It deletes organization rows; the cascade removes their data. It may use `ExecuteDelete` on the organization set. |
  | Row locks and the employee-number counter (ISO-15), in `Common/Persistence/RowLocks.cs` | Not a filter bypass: EF Core has no `FOR UPDATE` or `UPDATE … RETURNING`, so the file uses raw SQL, and each statement filters on the entered organization id, except first-run setup's advisory lock (SEC-33), which takes a fixed key before any organization exists and touches no row. |
  | The audit-table privilege statement ([`08-self-hosting.md`](08-self-hosting.md) HOST-47), in `Common/Persistence/MigrateCommand.cs` | Not a filter bypass: the one-shot `migrate` command runs one privilege statement before any organization is entered and reads or writes no tenant row. |

  Nothing else bypasses the filter: SEC-10 validates sessions inside the cookie's organization; provisioning and setup enter the new organization (ISO-05) before inserting; jobs enter each organization in turn (ISO-14). Listing or counting organizations needs no bypass, because the organization type is global.

### 3.4 Ids that arrive in a request

The query filter protects lookups. It does nothing for an id copied from a request onto a foreign-key property, because no lookup happens. That gap is closed by a rule, a helper and a test.

- **ISO-12** **Every id that arrives in a request is resolved inside the organization before it is used**: an id in the route identifies the resource and is loaded through the filtered context (`404` if absent, ISO-09); an id in the body that refers to another record (a manager, a department, a company, a policy, a category, a candidate, an offer, an asset, a document type, a sample file) is loaded through the filtered context before it is stored or acted on. Lists of ids (people to assign to a shift or a department, recipients of a mention, the scope of an announcement or a policy) are resolved as a set: duplicates removed, every member must resolve, and the resolved set, not the request's list, is what gets stored and notified.
- **ISO-13** Two helpers do this, in [`05-architecture.md`](05-architecture.md)'s common folder. `db.RequireAsync<T>(id)` resolves a route id; when it does not resolve, the answer is `404` with code `common.not_found` (ISO-09). `db.RequireReferenceAsync<T>(id, field)`, and its list form `db.RequireReferencesAsync<T>(ids, field)`, resolve a body id; when one does not resolve, the answer is `422` with code `common.invalid_reference` and the field name in `errors`, and nothing is written. Entity constructors and methods take the loaded related entity, not its id (`request.AssignTo(policy)`, not `request.PolicyId = body.PolicyId`), so the safe path is also the natural one.

### 3.5 Background work, caching and files

- **ISO-14** A background job that works on tenant data lists organizations (a global type), then for each one creates a new scope, enters that organization in its tenant context, and works through the ordinary filtered context. A job never holds two organizations in one scope.
- **ISO-15** No tenant data is cached in process memory, in a shared cache, in an output or response cache, or by any HTTP intermediary: `IMemoryCache`, `IDistributedCache`, `HybridCache` and the output-caching and response-caching middlewares are banned symbols in the API ([`06-tooling.md`](06-tooling.md)), and every `/api` response carries `Cache-Control: no-store` (SEC-63). Stored files are isolated by key and route (SEC-51, SEC-52). One file, `Common/Persistence/RowLocks.cs`, may use `FromSql`/`SqlQuery` for the locks and the counter of [`03-data-model.md`](03-data-model.md) DM-151–153 and DM-161; each statement filters on the entered organization id. The file is on the allow-list of ISO-11.

### 3.6 The three tests

These three tests are the guarantee. They run in `pnpm verify` ([`07-testing.md`](07-testing.md)); a change that breaks any of them does not merge.

- **ISO-16** **Model test** (`TenantModelTests`). Builds the EF Core model with no database and, for every entity type, asserts that it is either on the global list of ISO-04, or implements `ITenantOwned` with all of: a non-nullable `OrganizationId` column, a foreign key to the organization with cascade delete, and a query filter whose expression references `TenantContext.OrganizationId`. It also asserts that the save interceptor is registered on the context. Fails when someone adds an entity and forgets the marker, adds a global type without amending this chapter, or removes the convention.
- **ISO-17** **Endpoint and source test** (`EndpointMetadataTests`, which also carries AUTHZ-02). Starts the API in memory and enumerates every endpoint in the endpoint data source, and reads the source tree. It fails when:
  - an endpoint parameter, or a member of any request record, is named `organizationId`, or is named `createdBy`, `updatedBy`, `createdAt`, `updatedAt`, `actorId` or `occurredAt` (SEC-83);
  - a request record of a self-service endpoint (ISO-03; these are the endpoints whose matrix row in section 4.6 is "self" only) has a member that names a person;
  - `IgnoreQueryFilters` or a symbol of ISO-10 appears in a file not on the allow-list of ISO-11;
  - a type outside the closed list of ISO-05 calls `TenantContext.Enter`;
  - a response schema in the OpenAPI document has a property named `password`, `passwordHash`, `securityStamp`, `concurrencyStamp`, `tokenHash` or `token` (SEC-73).
- **ISO-18** **Two-organization sweep** (`CrossOrganizationSweepTests`). This is the test that proves isolation end to end. Setup and steps:
  1. **Fixture.** Two organizations, A and B, each provisioned with the full demo dataset of [`09-demo.md`](09-demo.md) (it contains at least one row of every record type) plus, where the dataset lacks one, one extra row of each tenant-owned type. The test host sets the demo write limit to unlimited for this class. The test keeps, for each organization, a map from entity type to the ids of its rows.
  2. **Caller.** B's HR Admin demo person, who satisfies every policy of AUTHZ-03 (Admin, the compensation permission, a demo organization, and at least one direct report; the fixture adds a report if the dataset gives none). A role never widens scope, so if the strongest caller cannot reach A, nobody can.
  3. **Warm-up.** Before anything else, the test calls every collection `GET` endpoint as A's HR Admin, so any cache that keys on something other than the caller would be filled with A's data.
  4. **Route ids.** For every operation in the committed OpenAPI document with a path parameter, the test substitutes the id of A's row of the matching type and sends the request as B, with a valid body built from B's own data where a body is needed. Expected: `404` for every method. Any other status fails, `403` included.
  5. **Body ids.** For every operation whose request body has a member that is a UUID or a list of UUIDs, the test sends a body that is valid with B's ids and replaces exactly one of them with A's id of the matching type, once per such member. Expected: `404` (when the route id is also involved) or `422` with code `common.invalid_reference` naming that member. Any `2xx` fails.
  6. **Lists.** Every collection `GET` called as B must not contain any id from A's maps anywhere in the JSON body.
  7. **No change.** After the run, a checksum of every tenant-owned table restricted to organization A equals the checksum taken before step 3.
  8. **Completeness.** The type of a path parameter or body member is found from the type map, assembled from each module's `tests/Features/<Module>/SweepMap.cs` (route prefix or member name to entity type, for example `employeeId` to the employee record), which the test discovers. An operation or member whose type the map does not know fails the test with a message to extend the map, so a new endpoint cannot be skipped silently.

  The sweep then runs steps 4 to 6 again as B's individual-contributor demo person (an Employee with no reports). Expected there: `403` or `404`, never `2xx`, and still no id of A in any body. A `403` is acceptable for this caller because it comes from the policy, before any id is looked at.

## 4. Authorization

Authorization answers one question per request: may this person do this to this record? It has two layers. A **policy** on the endpoint decides from facts about the caller alone (signed in, Admin, compensation permission, has direct reports, demo organization). A **resource check** in one `Access` service decides from the caller and the loaded record (self, manager of the person, never your own request). Both run on the server for every request; the interface only reflects their answers.

The access words used by every chapter mean exactly this:

| Access word | Meaning |
|---|---|
| anyone signed in | Any person with a valid session in the organization (SEC-10). |
| self | The person the record belongs to: the requester of a request, the holder of a balance, the subject of a profile, the author of an announcement or comment, the giver of praise, the recipient of a notification, the feedback provider of a candidate task assigned to them. |
| manager of the person | The person's direct reporting manager, read from the reporting line at the moment of the request. Not the manager's manager. Not a role. |
| Admin | A person whose account kind is Admin. |
| compensation permission | An Admin who holds the compensation permission. |

### 4.1 Deny by default

- **AUTHZ-01** The authorization fallback policy denies every request. An endpoint with no declaration is unreachable, which a developer sees on the first call. The fallback is never "any authenticated user", because under that a forgotten declaration silently opens an endpoint to every employee.
- **AUTHZ-02** Every endpoint, or the route group it belongs to, declares exactly one of: one named policy from AUTHZ-03, or the anonymous marker. The anonymous list is fixed:

  | Anonymous endpoint | Section |
  |---|---|
  | Sign-in, `POST /api/v1/session` | SEC-02 |
  | Password-reset request and completion, `POST /api/v1/password-resets` and `POST /api/v1/password-resets/complete` | SEC-23, SEC-24 |
  | Invitation preview and acceptance, `POST /api/v1/invitations/preview` and `POST /api/v1/invitations/accept` | SEC-87, SEC-24 |
  | Sign-out, `DELETE /api/v1/session` (with a valid session it rotates the security stamp; in every case it deletes the cookie) | SEC-10, SEC-12 |
  | Instance facts, `GET /api/v1/instance` | SEC-34 |
  | First-run setup code check and submit, `POST /api/v1/setup/code-check` and `POST /api/v1/setup` | SEC-33, SEC-34 |
  | Demo state, start and start-over: `GET /api/v1/demo`, `POST /api/v1/demo`, `POST /api/v1/demo/start-over` | SEC-38, [`09-demo.md`](09-demo.md) |
  | API reference and its OpenAPI document (`/api/v1/reference`, `/api/v1/openapi.json`), only while enabled | SEC-65 |
  | Health: liveness and readiness (not under `/api`) | [`08-self-hosting.md`](08-self-hosting.md) |

  The endpoint test (ISO-17, `EndpointMetadataTests`) fails on an endpoint with no declaration, with two, with a policy name that is not in AUTHZ-03, or with the anonymous marker but not on this list.

### 4.2 Policies

- **AUTHZ-03** The complete set of policies, in `Policies.cs`. No module adds one; a new policy requires a change to this chapter.

  | Policy | Passes when | Used by |
  |---|---|---|
  | `SignedIn` | The session passed SEC-10. | Me area endpoints, shared reads, approval endpoints (their resource check does the rest) |
  | `HasDirectReports` | `SignedIn`, and at least one person whose state is not Ended names the caller as reporting manager. | My team area endpoints |
  | `Admin` | `SignedIn`, and the caller's account kind is Admin. | Organization area endpoints |
  | `Compensation` | `Admin`, and the caller holds the compensation permission. | Other people's pay and the compensation catalog |
  | `DemoOrganization` | `SignedIn`, and the caller's organization is a demo organization that has not expired. | The demo person switch and other demo-only endpoints of [`09-demo.md`](09-demo.md) |

  All the facts these policies read come from the per-request load of SEC-10, so none of them costs a query of its own except `HasDirectReports`, which is one indexed existence query, run only on the endpoints that use it.
- **AUTHZ-04** The default policy (what a bare "require authorization" means) is `SignedIn`. Unauthenticated callers get `401`; authenticated callers who fail a policy get `403` with code `common.forbidden`.
- **AUTHZ-05** **Order of checks**, the same in every handler: authentication and session validation (SEC-10), then the endpoint policy, then the cross-site filter (SEC-27), then loading the record through the filtered context (`404` if absent or in another organization, ISO-09), then the resource check (`403`, AUTHZ-06), then the record's state check (`409` or `422`, owned by [`02-rules/`](02-rules/)). A handler never loads a record of another organization and then decides; the filter has already made it absent.

### 4.3 Resource checks

- **AUTHZ-06** One scoped `Access` service answers every resource question, and handlers ask it instead of comparing anything themselves:

  | Question | Answer |
  |---|---|
  | `IsSelf(personId)` | The caller is that person. |
  | `IsManagerOf(personId)` | That person's reporting manager is the caller. |
  | `CanRead(record)` | The matrix row for reading that record type allows the caller (section 4.6). |
  | `CanDecide(request, decision)` | AUTHZ-10. |
  | `Scope(listKind, scope)` | The predicate for a list (AUTHZ-09). |

  The same service computes the `can` flags returned to the web app (AUTHZ-24), so the interface and the API never disagree.
- **AUTHZ-07** No handler reads the account kind or the compensation flag directly. Only `Access`, `Policies.cs`, the session validation of SEC-10 and the account-administration endpoints of section 4.5 may reference them, plus the files that only carry or create them: the current user and its session facts, the `Account` entity and its mapping, the dummy account that evens sign-in timing (SEC-02), the session response that returns Access's flags, and the factory that creates the first Admin. The test's allow-list names each such file with its reason (D76). The endpoint and source test checks this by file.
- **AUTHZ-08** A record in the caller's own organization that the caller may not read answers `403`. (A record of another organization answers `404`, ISO-09.)
- **AUTHZ-09** **List scope.** A list of records that belong to people (leave requests, attendance corrections, expense claims, loans, documents, exits, attendance days, balances) has its scope fixed by its endpoint, following the paths of [`05-architecture.md`](05-architecture.md): the `/me/…` endpoints return the caller's own records (`SignedIn`); the team endpoints (`/api/v1/team/<noun>`) return the records of the caller's direct reports (`HasDirectReports`); the unprefixed module list returns everyone's (`Admin`, or `Compensation` for pay). An endpoint whose policy the caller fails answers `403`; no endpoint silently narrows. `Access.Scope(listKind, scope)` stays the single predicate the handlers call, applied in the query, never by filtering a loaded list.

### 4.4 Decisions on requests

A "decision" is any transition of a request that someone other than the requester performs: approve, reject, mark paid, mark paid out, mark completed, verify, reject a document, accept or reject an exit, and cancelling someone's approved leave. The state machines are in [`02-rules/`](02-rules/); who may perform each transition is here.

- **AUTHZ-10** **One decision rule for every workflow**, implemented once in `Access.CanDecide` and again, independently, in the entity's transition method (`request.Approve(actor, now)` refuses when `actor` is the requester), so that a handler that forgets the service still cannot let a person decide their own request:
  1. The caller is not the requester, meaning the person the request is about (the only exception is the sole Admin's own loan steps of AUTHZ-14). For a termination, the Admin who filed it is excluded as well. Otherwise `403` with the deciding module's own-request code from the catalogue of [`05-architecture.md`](05-architecture.md): `leave.own_request`, `attendance.own_request`, `expenses.own_request`, `compensation.own_request` (loans), `exits.own_request` or `documents.own_request`.
  2. The caller is eligible for that kind of decision (AUTHZ-11). Otherwise `403` with code `common.forbidden`.
  3. The request is in a state that allows the transition ([`02-rules/`](02-rules/)). Otherwise `409`.
- **AUTHZ-11** Who is eligible:

  | Decision | Eligible deciders |
  |---|---|
  | Approve or reject a leave request; cancel approved leave whose days are still in the future | manager of the person; any Admin |
  | Approve or reject an attendance correction | manager of the person; any Admin |
  | Approve or reject an expense claim | manager of the person; any Admin |
  | Mark an approved expense claim paid | any Admin |
  | Approve, reject, mark paid out or mark completed a loan | any Admin |
  | Approve or reject a resignation or a termination | any Admin |
  | Verify or reject a document | any Admin |

  In every row the requester is excluded (AUTHZ-10 step 1), even when they are an Admin or their own manager of record.
- **AUTHZ-12** **Routing** (who is notified and whose My team list shows the request) follows the approvers rule of [`02-rules/notifications.md`](02-rules/notifications.md) NTF-07: the requester's manager when the decision allows a manager and the person has one who can act, otherwise every Admin. Every Admin can always open the request from the Organization area, notified or not, and decide it under AUTHZ-11.
- **AUTHZ-13** **Automatic approval.** Enforces [`02-rules/cross-cutting.md`](02-rules/cross-cutting.md) X-47, which owns the rule. `Access.CanDecide` computes the eligible set (the deciders of AUTHZ-11 for that step who are activated, not suspended and whose employment has not ended; the requester and, for a termination, its filer excluded), and the transition method refuses an automatic step while that set is not empty. When it is empty the system takes the step and writes the audit event `approval.auto-approved` (SEC-81).
- **AUTHZ-14** **Acting on oneself.** Enforces [`02-rules/cross-cutting.md`](02-rules/cross-cutting.md) X-48. Through an Admin or compensation action nobody may, on their own record: approve or decide their own request (AUTHZ-10); suspend, restore, end, reactivate or cancel their own record; change their own account kind; grant or revoke their own compensation permission; edit their own punches or mark their own full day; adjust their own leave balance; change their own pay structure, even when holding the compensation permission; file a termination against themselves. These answer `403` with code `people.self_change` (module codes of AUTHZ-10 for decisions). The person files a request like anyone else, and another Admin or their manager decides it. The one exception (D64): when the sole Admin's own loan was approved automatically (AUTHZ-13), that Admin may record it paid out and then completed, and each step writes an audit event with the reason ([`02-rules/compensation-and-loans.md`](02-rules/compensation-and-loans.md) LOAN-17, LOAN-18).

### 4.5 Account administration

- **AUTHZ-15** **An organization always has at least one Admin who can act** ([`02-rules/people.md`](02-rules/people.md) PPL-49: activated, access not suspended, no end date recorded). Demoting an Admin to Employee, suspending an Admin's access, ending an Admin's employment, and approving an Admin's resignation or termination are refused with `409` and code `people.last_admin` when they would leave none. The check runs in the same transaction as the change, after locking the organization row (`SELECT … FOR UPDATE`), so two concurrent demotions cannot both pass.
- **AUTHZ-16** Promoting an Employee to Admin, demoting an Admin, suspending and restoring access, ending employment and reactivating are Admin actions on another person (AUTHZ-14). Each rotates the person's security stamp where SEC-12 says so, and writes an audit event (SEC-81).
- **AUTHZ-17** **The compensation permission.**
  - Only an Admin can hold it. The first Admin, created by first-run setup or by demo provisioning, holds it.
  - Only a holder grants it to another Admin, or revokes it from another holder. Nobody grants or revokes their own.
  - Demoting a holder to Employee removes it in the same transaction.
  - An organization always keeps at least one holder who can act (an Admin who can act under PPL-49 and holds the permission): revoking, demoting, suspending, ending the employment of, or approving the exit of the last holder is refused with `409` and code `people.last_compensation_holder`, until another Admin holds it. The organization-row lock of AUTHZ-15 covers this check too.
  - Granting or revoking rotates the person's security stamp and writes an audit event.

### 4.6 Permission matrix

- **AUTHZ-18** This matrix is normative. Each row is one action; a mark in a column means that access word allows it, subject to the notes. Where a row allows several words, any one of them suffices. "Self" includes "only on one's own record"; an empty cell means that word does not allow the action. Admins and holders of the compensation permission are also employees and have every "self" right on their own records. Anonymous endpoints are listed in AUTHZ-02, and the demo endpoints in [`09-demo.md`](09-demo.md).
- **AUTHZ-19** An action that a rules chapter adds and this matrix does not list is Admin-only until this matrix is amended. Whoever finds such an action raises it with the maintainers, citing the rule.

Legend: **Any** = anyone signed in, **Self**, **Mgr** = manager of the person, **Admin**, **Comp** = compensation permission.

#### Accounts and session

| Action | Any | Self | Mgr | Admin | Comp | Notes |
|---|---|---|---|---|---|---|
| Read own session and access summary | yes | | | | | AUTHZ-24 |
| Sign out | yes | | | | | SEC-12; also anonymous (AUTHZ-02), so an expired demo cookie is cleared (SEC-10) |
| Preview an invitation (person's name, organization's name) | | | | | | Anonymous, by token only (AUTHZ-02, SEC-87); no access word applies |
| Change own password | | yes | | | | Not in a demo organization (SEC-40) |
| Change own interface preferences (theme) | | yes | | | | |
| Issue or re-issue an invitation; cancel an invitation | | | | yes | | SEC-20; cancel only for a never-activated person with no history |
| Issue a password-reset link for a person | | | | yes | | SEC-21 |
| Change a person's account kind | | | | yes | | Not own (AUTHZ-14); last Admin (AUTHZ-15) |
| Grant or revoke the compensation permission | | | | | yes | Not own; last holder (AUTHZ-17) |
| Suspend or restore a person's access | | | | yes | | Not own; last Admin (AUTHZ-15); last holder (AUTHZ-17) |
| Read the sign-in activity card | | | | yes | | |

#### Organization and structure

| Action | Any | Self | Mgr | Admin | Comp | Notes |
|---|---|---|---|---|---|---|
| Read the organization's name, logo, time zone and currency | yes | | | | | |
| Edit organization settings | | | | yes | | |
| Read the About page and board members | yes | | | | | |
| Edit the About page, milestones and board members | | | | yes | | |
| List and read companies and departments (names, parent company) | yes | | | | | |
| Create, edit or delete a company or department | | | | yes | | Delete refused when in use ([`02-rules/`](02-rules/)) |
| Read the organization chart | yes | | | | | Directory card plus reporting line only (AUTHZ-28) |
| Read or write comments on a company record | | | | yes | | |

#### People

| Action | Any | Self | Mgr | Admin | Comp | Notes |
|---|---|---|---|---|---|---|
| Search and list the directory; read a directory card | yes | | | | | Invited and Active people ([`02-rules/people.md`](02-rules/people.md) PPL-60); fields in AUTHZ-28 |
| Read a private profile | | yes | | yes | | |
| Edit own contact details, emergency contact and picture | | yes | | | | Only those fields (AUTHZ-31) |
| Add a person; edit employment and every other non-pay field; change the sign-in email | | | | yes | | Email change not on a demo person (AUTHZ-21) |
| End employment; reactivate | | | | yes | | Not own; last Admin (AUTHZ-15); last holder (AUTHZ-17) |
| Download the import template; preview and run an employee import | | | | yes | | Pay fields, if the import format has any, need Comp (AUTHZ-30) |
| Export the people list | | | | yes | | SEC-56 |
| Read or write comments on an employee record | | | | yes | | |

#### Attendance and corrections

| Action | Any | Self | Mgr | Admin | Comp | Notes |
|---|---|---|---|---|---|---|
| Check in or check out | | yes | | | | Server clock only (SEC-58) |
| Read own attendance days and monthly summary | | yes | | | | |
| Read a person's attendance days and summary | | yes | yes | yes | | Mgr: direct reports only, read-only ([`02-rules/attendance.md`](02-rules/attendance.md) ATT-62) |
| Read the organization attendance report | | | | yes | | |
| Edit a person's check-ins (with a reason); mark a full day for selected people | | | | yes | | Not own records (AUTHZ-14) |
| File an attendance correction | | yes | | | | |
| Read an attendance correction | | yes | yes | yes | | The approver's view includes the day's original check-ins |
| Approve or reject an attendance correction | | | yes | yes | | Never own (AUTHZ-10) |

#### Shifts and holidays

| Action | Any | Self | Mgr | Admin | Comp | Notes |
|---|---|---|---|---|---|---|
| Read own current shift and the holidays that apply to self | | yes | | | | |
| Read a direct report's current shift | | | yes | yes | | [`02-rules/shifts-and-holidays.md`](02-rules/shifts-and-holidays.md) SHF-07 |
| List, create, edit or delete shifts; assign people to a shift | | | | yes | | |
| List, create, edit or delete holiday sets | | | | yes | | |

#### Leave

| Action | Any | Self | Mgr | Admin | Comp | Notes |
|---|---|---|---|---|---|---|
| Read the policies that apply to self and own balances | | yes | | | | |
| Read a person's balances | | yes | yes | yes | | Mgr: direct reports ([`02-rules/leave.md`](02-rules/leave.md) LEAVE-36) |
| List, create, edit or retire (valid until) leave policies | | | | yes | | |
| Override a person's balance (with a reason) | | | | yes | | Not own (AUTHZ-14) |
| File a leave request | | yes | | | | |
| Cancel own waiting leave request | | yes | | | | |
| Read a leave request | | yes | yes | yes | | |
| Approve or reject a leave request | | | yes | yes | | Never own |
| Cancel approved leave whose days are in the future | | | yes | yes | | Never own |
| Read who is away and the team calendar for direct reports | | | yes | | | `HasDirectReports`; approved leave, and waiting leave marked as requested ([`02-rules/dashboard-and-activity.md`](02-rules/dashboard-and-activity.md) DASH-34); holidays of the reports' shifts |
| Read who is away across the organization | | | | yes | | |

#### Compensation

| Action | Any | Self | Mgr | Admin | Comp | Notes |
|---|---|---|---|---|---|---|
| Read own pay structure and own payslip preview | | yes | | | | |
| Read another person's pay structure or payslip preview | | | | | yes | |
| Read the salary component catalogue (names and kinds) | | | | yes | | |
| Create, edit or deactivate salary components | | | | | yes | |
| Set a person's basic salary; assign, change or remove a person's components | | | | | yes | Not own (AUTHZ-14) |

#### Loans

| Action | Any | Self | Mgr | Admin | Comp | Notes |
|---|---|---|---|---|---|---|
| Request a loan | | yes | | | | |
| Read own loans | | yes | | | | |
| Read any person's loans | | | | yes | | |
| Approve, reject, mark paid out, mark completed | | | | yes | | Never own, except the sole Admin's paid-out and completed steps after an automatic approval (AUTHZ-14, D64) |
| Read active loan types | yes | | | | | Needed to request a loan |
| Create, edit or delete loan types | | | | yes | | |

#### Expenses

| Action | Any | Self | Mgr | Admin | Comp | Notes |
|---|---|---|---|---|---|---|
| Read expense categories and their fields | yes | | | | | Needed to file a claim |
| File a claim; edit or withdraw own claim while waiting | | yes | | | | |
| Read a claim | | yes | yes | yes | | |
| Approve or reject a claim | | | yes | yes | | Never own |
| Mark an approved claim paid | | | | yes | | Never own |
| List, create, edit or delete expense categories and fields | | | | yes | | |
| Read the expense summary | | | | yes | | |

#### Assets

| Action | Any | Self | Mgr | Admin | Comp | Notes |
|---|---|---|---|---|---|---|
| Read the assets one holds | | yes | | | | |
| Manage asset categories, types and assets; assign, return, change status; read the summary | | | | yes | | |

#### Documents

| Action | Any | Self | Mgr | Admin | Comp | Notes |
|---|---|---|---|---|---|---|
| Read document types and folders | yes | | | | | Needed to add one's own |
| Read own documents | | yes | | | | |
| Add own document | | yes | | | | Demo: a built-in sample file (SEC-53) |
| Read a person's documents | | | | yes | | |
| Add a document for a person | | | | yes | | |
| Verify or reject a document | | | | yes | | Never own |
| Delete a document | | yes | | yes | | Self: own, while Waiting or Rejected; Admin: any (D67, [`02-rules/documents.md`](02-rules/documents.md) DOC-25); every deletion audited |
| Read the list of documents expiring within 30 days | | | | yes | | |
| Manage document types and folders | | | | yes | | |
| Read organization documents and folders | yes | | | | | |
| Manage organization documents and folders | | | | yes | | |

#### Hiring

| Action | Any | Self | Mgr | Admin | Comp | Notes |
|---|---|---|---|---|---|---|
| Read the candidate tasks assigned to oneself (task, candidate name and intended job title) | | yes | | | | Feedback provider ([`02-rules/hiring.md`](02-rules/hiring.md) HIRE-13, D63) |
| Change the status and feedback of a task assigned to oneself | | yes | | | | Feedback provider (HIRE-12, D63) |
| Read and set an offer's pay (basic salary, payment method; `GET` and `PUT /api/v1/job-offers/{id}/pay`) | | | | | yes | The offer's own requests and responses carry neither ([`02-rules/hiring.md`](02-rules/hiring.md) HIRE-21) |
| Candidates, candidate tasks, job offers (create, edit, release, record the answer, delete), and "Hire" | | | | yes | | Every other hiring action |

#### Exits

| Action | Any | Self | Mgr | Admin | Comp | Notes |
|---|---|---|---|---|---|---|
| File a resignation; withdraw it while waiting | | yes | | | | |
| File a termination for a person | | | | yes | | Not against self |
| Read own exit | | yes | | | | |
| Read any exit | | | | yes | | |
| Approve or reject an exit | | | | yes | | Never own; last Admin (AUTHZ-15); last holder (AUTHZ-17) |

#### Announcements, praise and notifications

| Action | Any | Self | Mgr | Admin | Comp | Notes |
|---|---|---|---|---|---|---|
| Read announcements in one's current scope | yes | | | | | Admins read all; scope is live ([`02-rules/`](02-rules/)) |
| Post an announcement | | | | yes | | |
| Edit an announcement | | yes | | | | The author, even if no longer Admin |
| Delete an announcement | | yes | | yes | | Author or any Admin |
| Comment, reply, like, mention on an announcement one can read | yes | | | | | Mentions resolved inside the organization (ISO-12) |
| Edit a comment | | yes | | | | Its author |
| Delete a comment | | yes | | yes | | Its author or any Admin |
| Give praise | yes | | | | | Never to oneself |
| Read praise | yes | | | | | |
| Remove praise | | yes | | yes | | The giver or any Admin |
| List own notifications, read the unread count, mark one or all read | | yes | | | | Takes no person id (ISO-03) |

#### Home, dashboard, audit and search

| Action | Any | Self | Mgr | Admin | Comp | Notes |
|---|---|---|---|---|---|---|
| Read the employee home | | yes | | | | Own data plus directory-level data, and birthdays and work anniversaries as day and month (AUTHZ-33, D66) |
| Read the Admin dashboard | | | | yes | | Any pay aggregate needs Comp |
| Read the audit trail | | | | yes | | Compensation events need Comp (SEC-84) |
| Command search (pages and people) | yes | | | | | Returns only pages the caller may open and directory cards |

#### Files

| Action | Any | Self | Mgr | Admin | Comp | Notes |
|---|---|---|---|---|---|---|
| Upload a file to a record | | | | | | Allowed exactly when the caller may edit that record; never in a demo organization (SEC-53) |
| Download a file | | | | | | Allowed exactly when the caller may read the record it belongs to (SEC-52) |

- **AUTHZ-20** **Matrix test** (`PermissionMatrixTests`). The matrix is also test data: one entry per endpoint with the access words that allow it, kept by each module in `tests/Features/<Module>/AccessMatrix.cs` and discovered by the test. A table-driven integration test calls each endpoint as five callers built in one `Minimal` organization extended by the test builders (not a demo organization; demo-only refusals are covered by `DemoSessionTests`): an anonymous client, an Employee with no reports acting on a colleague's record, the manager of the record's person, an Admin without the compensation permission, and a holder of the compensation permission. For each caller it asserts the outcome the matrix gives: allowed means neither `401` nor `403`; not allowed means `401` for the anonymous client and `403` otherwise. A second assertion fails when an endpoint in the endpoint data source has no entry, so the test data cannot fall behind the API. Self rows are additionally tested with the caller acting on their own record. The Files rows, whose answer depends on the parent record, are covered by `UploadTests` (section 10).

### 4.7 Demo people

- **AUTHZ-21** In a demo organization the three demo people cannot be suspended, have their employment ended, have their account kind changed, their sign-in email changed or their reporting manager changed, and the HR Admin demo person cannot lose the compensation permission; these answer `403` with code `demo.person_protected`. This keeps the demo bar working for the whole lifetime. Everything else stays as in the matrix.

### 4.8 What the web app is told

- **AUTHZ-22** The web app decides nothing about access. Every page guard and every visible action is derived from answers the API computed with the same `Access` service that enforces them. The API remains the gate: a page guard exists for navigation, not for protection.
- **AUTHZ-23** No permission comes from configuration, an environment variable or a list of email addresses.
- **AUTHZ-24** The session endpoint (`GET /api/v1/session`, policy `SignedIn`) returns the shape owned by [`05-architecture.md`](05-architecture.md) API-75:

  ```json
  {
    "user": { "id": "…", "employeeId": "…", "displayName": "…", "email": "…", "pictureUrl": null },
    "organization": { "name": "…", "logoUrl": null, "timeZone": "…", "currency": "…",
                      "isDemo": true, "demoEndsAt": "2026-12-06T18:00:00+00:00", "demoPerson": "hrAdmin" },
    "capabilities": { "isAdmin": true, "isManager": true, "hasCompensationPermission": true, "hasFeedbackRequests": false }
  }
  ```

  `capabilities.isManager` is true when the caller passes `HasDirectReports`, `isAdmin` when they pass `Admin`, and `hasCompensationPermission` when they pass `Compensation`; `hasFeedbackRequests` is true when the caller is the feedback provider of at least one candidate task not yet Passed or Failed, and shows the feedback requests page of the Me area. The areas follow: the Organization area needs `isAdmin`, the My team area needs `isManager`, the Me area is always open. Outside a demo organization `isDemo` is false and `demoEndsAt` and `demoPerson` are null; the values of `demoPerson` (`hrAdmin`, `teamLead`, `contributor`) are fixed in [`09-demo.md`](09-demo.md). The demo person values are a string enum in the OpenAPI document, so the web app has one generated type for them and no hand-written role enum. Records whose actions depend on the caller carry a `can` object computed by `Access` (for example `{ "approve": true, "reject": true, "cancel": false, "edit": false, "delete": false }`); the web app shows an action only when its flag is true.
- **AUTHZ-25** The web app's route groups for the Organization area, the My team area and the compensation pages each have a layout that reads the session on the server and calls `notFound()` when the corresponding flag is false; the root application layout sends a caller with no session to sign-in. Navigation, breadcrumbs, settings tabs and command-search page results are built from the route table filtered by the same flags; a settings page opens on the first tab the caller can see. The web container has no route handler or server action that takes an organization id, a person id for the caller, or any credential, and forwards `/api/*` unchanged ([`05-architecture.md`](05-architecture.md)).
- **AUTHZ-26** **Web guard test** (`apps/web/src/lib/session/area-guards.test.ts`, in the web unit layer of [`07-testing.md`](07-testing.md)). For each guarded route group, a request as a session whose flag is false receives the not-found page, and the navigation built for that session contains no link into the group.

## 5. Data exposure

- **AUTHZ-27** **Responses name their fields.** Every response is a record declared for that endpoint, filled by a projection in the query. No endpoint returns an entity, an anonymous object built from an entity, or a dictionary of an entity's properties, and no response record has an extension-data member.
- **AUTHZ-28** **Three levels of an employee's data.** Every field of a person belongs to exactly one level, and a response that carries a field must be one the caller may read at that level:

  | Level | Fields | Who reads it |
  |---|---|---|
  | Directory card | id, full name, job title, department, work email, picture. The organization chart adds the id of the person's reporting manager. The employee home adds the day and month of birth and of joining for its birthdays and work anniversaries, never the year or an age (AUTHZ-33). | anyone signed in |
  | Private profile | Everything else about the person that is not pay: personal contact details, emergency contact, date of birth, address, company, employee number, joining and end dates, shift, employment state, account kind, access state, documents, record comments (Admin only). | self, Admin |
  | Compensation | Basic salary, payment method, salary components and their amounts, the payslip preview, and any figure computed from them. | self, compensation permission |

  The authoritative field list per entity is in [`03-data-model.md`](03-data-model.md); a field added there without a level is a review error.
- **AUTHZ-29** A manager reads their direct reports' directory cards and the requests they may decide, with the facts needed to decide them (dates, days, reason, the available balance for that policy, the day's check-ins for a correction, the claim's items and receipts). Managing a person does not open their private profile or their pay.
- **AUTHZ-30** Compensation fields appear only in the responses of compensation endpoints (own pay for self; others' pay behind `Compensation`). They never appear in a directory card, a private profile, a people list, an export without the permission, a notification text, an audit-trail entry read without the permission, the Admin dashboard without the permission, or command search. If the employee import format carries pay fields ([`02-rules/`](02-rules/)), importing them requires the compensation permission, checked before any row is read.
- **AUTHZ-31** **No mass assignment.** Request records list exactly the fields an endpoint may change, and handlers copy them one by one. Nothing maps a request onto an entity by reflection or by a mapping library. Separate endpoints change separate things: the self-service profile endpoint accepts only contact details, emergency contact and picture; employment, account kind, access state, sign-in email and pay each have their own Admin or Compensation endpoint. JSON deserialization rejects unknown members (`UnmappedMemberHandling.Disallow`), so a request that adds a field the record does not declare answers `400` instead of being silently trimmed.
- **AUTHZ-32** Data derived for other surfaces follows the same levels: command search returns directory cards; notification texts name people by name and records by title and never include a private-profile or pay field of another person; exports carry exactly the fields of the list response the caller may read; record comments are Admin-only.
- **AUTHZ-33** The employee home shows the caller's own data and organization-wide items any signed-in person may read (announcements, praise, holidays that apply to them, birthdays and work anniversaries). Birthdays and work anniversaries appear for anyone signed in as day and month only, never the year or an age (D66); the home response carries no birth or joining year. It shows no other private-profile field of another person.
- **AUTHZ-34** **Exposure test** (`ResponseShapeTests`). Over the committed OpenAPI document: the directory card schema has exactly the properties of AUTHZ-28; the compensation property names (`basicSalary`, `paymentMethod`, `components`, `componentAmount`, `grossPay`, `netPay`, `totalDeductions`, and any other name [`03-data-model.md`](03-data-model.md) marks as pay) appear only in schemas reachable from operations whose policy is `Compensation` or that the matrix marks self-only for compensation; and no request schema reachable from the self-service profile operation has a property outside its allowed list.

## 6. Files, input and output

### 6.1 Request limits and validation

- **SEC-44** **Request size.** The API's global request-body limit is 1 MB. File upload endpoints allow 5 MB plus 64 KB of multipart overhead; the employee import endpoint allows 2 MB. Larger bodies answer `413` with code `common.payload_too_large`. The web container's forwarding of `/api/*` must pass bodies up to these sizes unchanged ([`05-architecture.md`](05-architecture.md) confirms the setting).
- **SEC-45** Every string member of every request record has a maximum length (data annotation), and every collection member a maximum count. Defaults when a rules chapter gives none: names and titles 200 characters, free text (reasons, comments, descriptions, announcement bodies) 4,000, a single-line note 500, email 254, password 128 (SEC-15), id lists 500 entries. The endpoint and source test fails on a string or collection member without a limit.
- **SEC-46** Shape errors answer `400` with field errors and never echo the submitted value of a field named like a password or a token.

### 6.2 User-written text

- **SEC-47** Everything a person types (announcements, comments, praise, reasons, notes, names, custom expense fields, record comments) is stored as plain text and rendered as plain text by React's normal escaping. There is no rich text, no Markdown rendering and no automatic linking in the first release; a URL typed into an announcement shows as text. `dangerouslySetInnerHTML` and any HTML-from-string API are banned by lint in the web app ([`06-tooling.md`](06-tooling.md)).
- **SEC-48** Mentions are stored as resolved person ids (ISO-12) next to the text, and rendered by building React elements from the text and the ids, never by inserting markup.
- **SEC-49** Email templates are written in the API and fill user-provided values (names, organization name) through HTML encoding; a template never includes free text a user typed other than names.

### 6.3 Files

- **SEC-50** Files reach Tenure only through the API. There is no upload route in the web app, no presigned URL and no direct access to storage from the browser. Storage sits behind one interface with save, open, delete and delete-by-organization ([`08-self-hosting.md`](08-self-hosting.md) for the disk location).
- **SEC-51** **Storage.** A stored file's key is `org/{organizationId}/{uuidv7}`. The original file name, the detected content type, the size and the owning record live in a tenant-owned row ([`03-data-model.md`](03-data-model.md)). The original name is metadata only: it is cut to 255 characters, stripped of path separators and control characters, and never used to build a path.
- **SEC-52** **Download** (`GET /api/v1/files/{id}`) loads the file row through the filtered context (`404` for another organization), then applies the read rule of the record it belongs to (matrix, Files). The response sets `Content-Type` to the stored detected type, `X-Content-Type-Options: nosniff`, `Content-Security-Policy: default-src 'none'; sandbox`, `Cache-Control: private, no-store`, and `Content-Disposition: attachment` with the cleaned original name for PDFs; pictures are served inline. Deleting a file follows the edit rule of its record.
- **SEC-53** **Demo organizations accept no uploads.** Every upload endpoint answers `403` with code `demo.uploads_disabled` in a demo organization; where a sample key is given instead of a file, it is accepted. Wherever a file is needed, the visitor picks a built-in sample file: samples ship read-only inside the API image, are listed by a fixed sample id, are attached by reference (no copy), and are served through the same download route and rules. Employee import in a demo organization runs on a built-in sample spreadsheet the same way.
- **SEC-54** **Allowed content.** The type is detected from the file's first bytes, never from the extension or the declared content type, and must be one of: JPEG, PNG or WebP for pictures; those plus PDF for documents, expense receipts, announcement attachments and other attachments. SVG, HTML and every other type are refused with `422` and code `common.file_type_not_allowed`. Size is at most 5 MB, enforced while the body is read: the upload stops at the first byte past the limit and answers `413` with code `common.payload_too_large`, and nothing is stored.
- **SEC-55** **Employee import.** The file is parsed on the server, in memory, with at most 1,000 data rows (a demo organization's own row limits in [`09-demo.md`](09-demo.md) also apply). Cells are read as values: a formula cell yields its cached value as text and is never evaluated. Matching existing people uses only the caller's organization (ISO-07) by employee number; the uniqueness of employee numbers per organization is a database constraint ([`03-data-model.md`](03-data-model.md)).
- **SEC-56** **Export** is produced on the server as CSV or Excel. An export endpoint has the same policy, scope and resource checks as the list it exports, and carries exactly that list's response fields (AUTHZ-32). At most 10,000 rows per export (`422 common.export_too_large`). Every text cell whose value begins with `=`, `+`, `-`, `@`, a tab or a carriage return is written with a leading apostrophe, and Excel cells are written as text or numbers, never as formulas.
- **SEC-57** **Images in the web app.** Pictures and other files from the API are shown with a plain image element (or the framework image component with optimization turned off), never through the framework's image optimizer, which would fetch them without the user's session and act as a proxy. The web app configures no remote image hosts.

### 6.4 Evidence comes from the server

- **SEC-58** Check-in and check-out take no time, date, location, address or device field: the time is the server clock (`TimeProvider`), the day is computed in the organization's time zone, and nothing else is recorded. No geolocation, reverse geocoding or address lookup exists anywhere in Tenure.
- **SEC-59** Error responses never carry an exception message, a stack trace, a SQL fragment or a configuration value. A `500` answers a generic ProblemDetails body with a trace id only; the details go to the log ([`05-architecture.md`](05-architecture.md) owns the error pipeline).

## 7. Secrets and configuration

- **SEC-70** Every secret and every deployment-specific value comes from the environment, bound to typed options and validated at start. A missing or malformed required value stops the process with a message that names the key and never prints a value. The only required secret is the database connection; SMTP credentials and the setup code are optional. Nothing in the repository has a working default for any of them ([`08-self-hosting.md`](08-self-hosting.md) lists the keys).
- **SEC-71** The repository carries `.env.example` with every key and a placeholder that does not work. No `appsettings*.json` file in the repository holds a connection string, a password, a key or a token; the source test (ISO-17) fails when one does (a non-empty value under a key whose name contains `ConnectionString`, `Password`, `Secret`, `Key` or `Token`).
- **SEC-72** **Nothing secret is logged.** No configuration value is ever written to a log. Direct console writes (`Console.Write*`) outside `Common/Hosting/ConsoleOutput.cs`, the one writer of a console command's result ([`05-architecture.md`](05-architecture.md) API-02), and EF Core's sensitive-data logging (`EnableSensitiveDataLogging`, outside test projects) are banned symbols ([`06-tooling.md`](06-tooling.md)). Request and response bodies are not logged. The one exception is the generated setup code (SEC-32). A start-up test (`StartupTests`) captures the log output of an API start and fails if it contains the connection string's password or the configured SMTP password.
- **SEC-73** **No secret in a response.** No response carries a password, a password hash, a security stamp, a concurrency stamp, an account token or its hash, a configuration value, or a data-protection key. The only credential ever returned is the invitation or reset link shown once to the issuing Admin when no SMTP is configured (SEC-22). Checked by ISO-17.
- **SEC-74** Container images contain no secret in any layer: the build context excludes `.env*` files and local settings, images run as a non-root user, and configuration reaches the container only as environment variables at run time ([`08-self-hosting.md`](08-self-hosting.md)).
- **SEC-75** `.gitignore` excludes from the first commit: `.env` and every `.env.*` except `.env.example`, build output (`bin/`, `obj/`, `.next/`, `out/`), IDE state (`.vs/`, `.idea/`, `.history/`), local data and volume folders, logs, and the brand deny-list file `.denylist.local` (SEC-78).
- **SEC-76** **The browser and the web container hold no credentials.** No service credential, API key or secret is read by the web app, and the web app has no `NEXT_PUBLIC_*` variable. Tenure calls no third-party service at run time: no error telemetry, no analytics, no session replay, no external font, image or script host, no mail API. The one exception is off by default: the public demo pages may report visits to the operator's own Umami ([`09-demo.md`](09-demo.md) DEMO-73). The API's only outbound connections are the database and, when configured, the SMTP server.
- **SEC-77** **The secret scanner** (gitleaks, in the pre-commit hook, [`06-tooling.md`](06-tooling.md)) scans every staged change with its default rule set plus rules for: private keys, connection strings with a password segment, JWT-shaped strings, and assignments of a non-placeholder value to a key whose name contains `password`, `secret`, `token` or `apikey`. It is never bypassed; a false positive is fixed with an allow-list entry in `.gitleaks.toml` that names the file and the reason.
- **SEC-78** **The brand deny-list.** The pre-commit hook also refuses a staged change that contains any string from a private deny-list of names and domains that must never appear in this repository. Because the strings themselves must not be published, the list is never committed: the hook reads it from `.denylist.local` at the repository root (gitignored, SEC-75), or from the path in the environment variable `TENURE_DENYLIST_FILE` when that is set, and skips this check with a one-line notice when neither file exists (contributors other than the owner do not have the list). The check is a case-insensitive substring match over the added lines of the staged diff.
- **SEC-79** Before the repository is first made public, and before each tagged release, the maintainer runs the secret scanner over the whole history and the deny-list over the whole tree; both must report nothing ([`06-tooling.md`](06-tooling.md) gives the commands).

## 8. Transport and headers

- **SEC-60** **One origin, no CORS.** The browser reaches everything through the web container's origin; the web container forwards `/api/*` to the API on a private network. The API registers no CORS policy, so a browser refuses any cross-origin call to it by default, which is the desired behaviour. A self-hoster who exposes the API on another origin is outside the supported setup.
- **SEC-61** **Client address.** The API takes the client address from the header the operator names (`Tenure:Http:ClientIpHeader`; `CF-Connecting-IP` on the hosted demo behind the tunnel) **only when the request's immediate peer is inside the configured trusted networks** (by default the private network the Compose file gives the web container); when no header is named, or it is missing or invalid, it uses the peer address, which is the web container's, so all visitors share one rate-limit partition. `X-Forwarded-For` is never read: the Next.js server keeps a value the client sent and adds the connecting address only when none was sent. The address is used only to partition rate limits (SEC-29) and is never stored (SEC-85). The configuration keys and the Compose network are in [`08-self-hosting.md`](08-self-hosting.md). An integration test (`ClientAddressTests`) shows that the named header is honoured from a trusted peer and ignored from any other, and that `X-Forwarded-For` never changes the address.
- **SEC-62** The API never derives the scheme, host or port from request headers. Links in emails and copyable links, the cookie's `Secure` flag and prefix (SEC-08), and the origin check of SEC-27 all use the configured public URL. The API does not redirect to HTTPS and does not send HSTS: TLS ends in front of the web container (at the tunnel on the hosted demo, at the self-hoster's proxy otherwise), and an application redirect behind it would loop.
- **SEC-63** **Response headers.**

  | Header | Value | Set by |
  |---|---|---|
  | `Content-Security-Policy` | Pages: `default-src 'self'; script-src 'self' 'nonce-{n}' 'strict-dynamic'; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; font-src 'self'; connect-src 'self'; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'` (SEC-64). On `/`, `/demo` and `/demo/ended`, `connect-src` also names the visit counter when one is set ([`09-demo.md`](09-demo.md) DEMO-73). API JSON responses: `default-src 'none'; frame-ancestors 'none'`. Files: SEC-52. | web container for pages; API for its own responses |
  | `Strict-Transport-Security` | `max-age=31536000` (no `includeSubDomains`, no `preload`), only when the public URL is `https` | the reverse proxy (`docs/self-hosting.md`), because the web container does not know the public URL |
  | `X-Content-Type-Options` | `nosniff` | both |
  | `Referrer-Policy` | `same-origin` | both |
  | `X-Frame-Options` | `DENY` | both |
  | `Permissions-Policy` | `camera=(), microphone=(), geolocation=(), payment=(), usb=()` | web container |
  | `Cross-Origin-Opener-Policy` | `same-origin` | web container |
  | `Cache-Control` | `no-store` on every `/api` response (files: SEC-52). Pages: `private, no-store, no-transform`; they are rendered per request, and `no-transform` keeps a CDN from rewriting the HTML, which would break the page's CSP and hydration | API; web container |
  | `X-Robots-Tag` | `noindex, nofollow` on every path except the landing page `/` | web container |
  | `Server`, `X-Powered-By` | not sent | both |

- **SEC-64** The page CSP uses a fresh nonce per request, generated in the web app's request-boundary file and passed to the framework so its own scripts and the theme script (which must run before paint) carry it. `'unsafe-eval'` is added in development only. Fonts are self-hosted at build time. A page that needs anything outside this policy is a design error, not a reason to widen it.
- **SEC-65** **API reference.** The interactive API reference and the OpenAPI document are served by the API, under `/api`, only when the configuration flag for them is on (off by default, on for the hosted demo; key in [`08-self-hosting.md`](08-self-hosting.md)); otherwise both answer `404`. The reference page's assets ship with the API, not from a third-party host, and the page has its own CSP that allows exactly those assets. Calls made from it carry the visitor's own cookie and pass the same policies as any other call.
- **SEC-66** The web container's health route is outside `/api` (so it is not forwarded), and the API's health routes are outside `/api` (so they are not reachable from the internet). Readiness answers a bare status with no detail.

## 9. Audit

- **SEC-80** **Audit events are append-only.** They live in a tenant-owned `audit_events` table, separate from record comments ([`03-data-model.md`](03-data-model.md)). There is no endpoint that edits or deletes one; the save interceptor refuses a modification or deletion (ISO-08); they disappear only with their organization (cascade).
- **SEC-81** **What is recorded.** Each event has: the instant (from `TimeProvider`), the organization (stamped by the interceptor), the actor kind (`person` or `system`), the actor's person id when the actor is a person, an action code, the target record type and id, and the changed fields. The shape of the changes and the action codes (lower-case, dotted) follow [`02-rules/dashboard-and-activity.md`](02-rules/dashboard-and-activity.md) ACT-01 and ACT-05, which also list the sensitive fields recorded without values. Events are written explicitly by the command, in the same transaction as the change they describe (ACT-02).

  | Recorded | How |
  |---|---|
  | Every create, update and delete of a tenant-owned record by a person | Explicitly, by the command, with the changed fields (ACT-02) |
  | Successful password sign-in, demo entry and demo person switch; sign-out, own password change, completed reset, accepted invitation | Explicitly, in the identity and demo handlers |
  | Invitation or reset link issued (never the link) | Explicitly |
  | Account kind changed, compensation permission granted or revoked, access suspended or restored, employment ended or reactivated | Explicitly, with old and new value |
  | Every decision on a request (AUTHZ-11), every automatic approval (AUTHZ-13), and the sole Admin's own loan steps of AUTHZ-14 with the reason (D64) | Explicitly, with the decision and the actor or `system` |
  | Every document deletion (D67) | Explicitly |
  | Admin edits of check-ins and full-day marking, with the reason; the removed times when a correction is approved | Explicitly |
  | Leave balance override, with the reason | Explicitly |
  | First-run setup completed; recovery link printed (SEC-35) | Explicitly, actor `system` |
  | Demo provisioning | One event "Demo organization created", actor `system`, plus the seeded events of [`09-demo.md`](09-demo.md) SEED-62 |

  Never recorded in any event: passwords, hashes, security stamps, tokens, links, or file contents.
- **SEC-82** The actor, the instant and the organization are taken on the server: the actor from the validated session (in a token flow of SEC-24, the person the token is for; `system` for jobs, setup, provisioning and the recovery command), the instant from `TimeProvider`, the organization from the tenant context. Actor columns hold plain ids with no foreign key, so ending a person's employment never touches history ([`03-data-model.md`](03-data-model.md)).
- **SEC-83** No request record carries an actor, an author, a creation or update instant or an audit field (`createdBy`, `updatedBy`, `createdAt`, `updatedAt`, `actorId`, `occurredAt`); checked by ISO-17.
- **SEC-84** **Reading the audit trail** is Admin-only. Events whose target is a compensation record, and the pay fields of any event, are returned only to holders of the compensation permission; for other Admins those events are left out of the list. The audit trail of a record is read through that record's own access rule first (ISO-09, AUTHZ-08).
- **SEC-85** No client address, user agent, device text or location is stored anywhere, in audit events or elsewhere. Client addresses live only in memory, in the rate limiter's partitions.
- **SEC-86** The sign-in activity card on the Admin dashboard reads the sign-in events of SEC-81 (person, instant), demo entries and demo person switches included. There is no per-provider breakdown, because there is one sign-in method.

## 10. Security test register

These tests are part of the API and web suites of [`07-testing.md`](07-testing.md) and run in `pnpm verify`. Each one exists because the failure in its last column is easy to reintroduce by accident; removing or weakening one requires a change to this chapter. Test names are class or file names; the cases inside follow the requirement text.

| Test | Requirements | Fails when |
|---|---|---|
| `TenantModelTests` | ISO-04, ISO-06, ISO-07, ISO-08 | An entity type is neither global nor tenant-owned with its filter and cascade, or the interceptor is not registered. |
| `EndpointMetadataTests` | AUTHZ-01, AUTHZ-02, AUTHZ-03, AUTHZ-07, ISO-02, ISO-03, ISO-11, SEC-17, SEC-45, SEC-71, SEC-73, SEC-83 | An endpoint has no policy or an unknown one; an anonymous endpoint is not on the list; a request takes an organization id, an audit field, or (outside SEC-17's list) a password for another person; a self-service request names a person; a filter bypass or raw SQL sits outside the allow-list; a request string has no length limit; a committed settings file holds a secret; a response schema carries a hash, stamp or token. |
| `CrossOrganizationSweepTests` | ISO-09, ISO-12, ISO-13, ISO-15, ISO-18 | Any id of another organization, in a route or in a body, is accepted, changes data, or appears in a list, for any role. |
| `PermissionMatrixTests` | AUTHZ-18, AUTHZ-19, AUTHZ-20 | An endpoint allows or refuses a caller differently from the matrix, or an endpoint has no matrix entry. |
| `DecisionRuleTests` | AUTHZ-10, AUTHZ-11, AUTHZ-12, AUTHZ-13 | For any decision kind: a person decides their own request; an employee who is not the person's manager, or is their manager's manager, decides; a manager decides an Admin-only kind; automatic approval happens while another eligible decider exists, or does not happen when none exists; a Waiting request whose only eligible decider later becomes ineligible (the manager's end date passes, or the decider's access is suspended) is approved automatically by the same transaction or by the next daily run ([02-rules/cross-cutting.md](02-rules/cross-cutting.md) X-47); a sole decider is suspended while a request waits on them and the request is not approved in that transaction; an automatic step whose approval-time check fails is taken instead of staying Waiting, or the change that triggered it does not commit. |
| `SelfChangeTests` | AUTHZ-14, AUTHZ-16 | An Admin or a compensation holder changes their own check-ins, balance, pay, account kind, compensation permission, access or employment directly; or the sole Admin's own automatically approved loan cannot be marked paid out and completed, or those steps write no audit event. |
| `LastAdminTests` | AUTHZ-15, AUTHZ-17 | Any of demote, suspend, end employment, revoking the permission, or approving an exit leaves an organization with no Admin or no compensation holder who can act (PPL-49), including two such changes sent concurrently. |
| `ListScopeTests` | AUTHZ-08, AUTHZ-09 | A list returns another person's records to a caller whose scope does not cover them, or a team or organization list endpoint answers anything but `403` to a caller who fails its policy. One case per `team/…` endpoint of [`05-architecture.md`](05-architecture.md) API-56 (`team/leave-requests`, `team/leave-calendar`, `team/attendance-days`, `team/attendance-corrections`, `team/expense-requests`, `team/overview`, `team/waiting`): it returns only the caller's direct reports' records, and answers `403` to a caller with no reports. |
| `ResponseShapeTests` | AUTHZ-27, AUTHZ-28, AUTHZ-30, AUTHZ-31, AUTHZ-34 | The directory card gains a field; a pay field appears outside compensation endpoints; the self-service profile accepts a field outside its list; an unknown request member is accepted. |
| `SignInTests` | SEC-01 to SEC-05, SEC-10 | A sign-in sent with a valid session cookie of another user fails or does not replace the cookie; an unknown email, a wrong password, a demo user or a locked account can be told apart by status, body, headers or cookies; a failed attempt on a known account does not increment its lockout counter, or a successful sign-in stores no sign-in event; lockout does not engage after 5 failures or does not end after 15 minutes. |
| `SessionRevocationTests` | SEC-09, SEC-10, SEC-12, SEC-13, SEC-42 | A cookie issued before any event in SEC-12's table, or after an end date or a demo expiry has passed, is still accepted on the next request; or an access change in the database is not seen on the next request. |
| `PasswordResetTests` | SEC-19, SEC-21 to SEC-26 | The reset request answers differently for an unknown email, or returns a token; a token works twice, after its lifetime, after a newer one was issued, or for an invited, suspended or ended account. |
| `InvitationTests` | SEC-19, SEC-20, SEC-22, SEC-24, SEC-87 | An account can be activated without the token; the preview answers for a used, revoked, expired or unknown token differently from `identity.link_invalid`, returns any field beyond the two names, or consumes the token; a valid token of a demo organization gets anything but `403 demo.feature_disabled`; a preview or acceptance sent with a session cookie answers differently from the same request without it; a token outlives 7 days, works twice, or works after a newer one revoked it; the link is returned when SMTP is configured, or the email goes to any address other than the stored one. |
| `CrossSiteRequestTests` | SEC-27 | A state-changing request with `Sec-Fetch-Site: cross-site` or `same-site`, or a foreign `Origin`, is accepted on any endpoint, anonymous ones included. |
| `RateLimitTests` | SEC-29, SEC-30 | An anonymous route accepts more requests per address than its limit. |
| `ClientAddressTests` | SEC-61 | The named header is honoured from an untrusted peer or ignored from the trusted one, or an `X-Forwarded-For` header changes the address. |
| `SetupTests` | SEC-31 to SEC-34 | Setup or the code check is reachable while a non-demo organization exists or while the demo is enabled; a wrong code is accepted by the code check or the submit; two concurrent submissions create two organizations; a fresh instance has any user; `GET /api/v1/instance` returns a field beyond its three. |
| `DemoSessionTests` | SEC-10, SEC-36 to SEC-43, AUTHZ-21 | The switch accepts a user id or works outside a demo organization (`403 demo.only`); a demo user can sign in with a password, reset or set one; a demo organization sends email; a demo person can be suspended, demoted, or have their email or reporting manager changed; an expired demo cookie makes `GET /api/v1/instance`, the demo endpoints or sign-out fail instead of being cleared; on any other endpoint, a demo ticket past its organization's expiry, or whose organization was already deleted, answers anything but `401 demo.expired`. |
| `UploadTests` | SEC-50 to SEC-54 | An upload is accepted without the edit right on its record, in a demo organization, with a type detected as anything outside the allow-list, or past 5 MB; a file of another organization downloads; download headers are missing. |
| `ImportExportTests` | SEC-55, SEC-56, AUTHZ-30 | An import matches or changes a person of another organization; a formula is evaluated; an export carries a field the list does not, or a cell that starts a formula. |
| `StartupTests` | SEC-70, SEC-72 | The API starts without its connection string, or a start-up log contains a configured password; or an optional `Tenure__*` variable set to an empty string stops the start or replaces its default. |
| `AuditTests` | SEC-80 to SEC-84 | An audit event can be modified or deleted; an actor or instant comes from a request; a compensation event reaches an Admin without the permission. |
| `ResponseHeadersTests` | SEC-52, SEC-60, SEC-63, SEC-64 | A page, an API response or a file response lacks a header of SEC-63, the CSP has no nonce or allows inline script, or any CORS header is sent. |
| `apps/web/src/lib/session/area-guards.test.ts` (web unit) | AUTHZ-25, AUTHZ-26 | A guarded route group renders for a session whose flag is false, or the navigation links into it. |

## 11. Open points

None open.
