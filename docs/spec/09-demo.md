# 09 — Demo

This chapter covers the public demo: how a visitor gets a private, fully populated demo organization with one click and no sign-in form, the three demo people the visitor can act as, the demo bar, the fixed dataset every visitor receives and what each demo person finds on every page, isolation between visitors, the 4-hour lifetime and cleanup, the abuse limits, what is disabled inside a demo organization, and the landing page's behaviour. Read it if you build the demo feature (provisioning, the seeders, the demo bar, cleanup, limits), the landing page, or any module whose pages must show the seeded story. Whoever changes a module should read section 5 for it, because the seed must satisfy that module's rules.

Requirement prefixes: `DEMO` for behaviour and limits, `SEED` for the dataset.

The demo is not a separate product or deployment. A hosted demo is an ordinary deployment ([08-self-hosting.md](08-self-hosting.md)) with `Tenure__Demo__Enabled=true`. A demo organization is an ordinary Organization with a demo flag and an expiry time; the same Organization filter, authorization and tests protect it ([04-security.md](04-security.md)). Sessions, cookies and the cross-organization isolation mechanism are owned by [04-security.md](04-security.md); the columns named here (demo flag, expiry, provisioning key, the three demo people) are defined in [03-data-model.md](03-data-model.md); the business rules the seed must satisfy are in [02-rules/](02-rules/).

## 1. Terms used in this chapter

| Term | Meaning |
|---|---|
| Demo person | One of the three people a visitor can act as: the HR Admin, the team lead, the contributor (section 3). |
| P | The provisioning instant (UTC), read once from the injected clock at the start of provisioning. |
| Z | The demo organization's time zone: the IANA zone the visitor's browser reports, or `UTC` when it is missing or unknown to the server. |
| T | The calendar date of P in Z ("today" for the story). |
| now-local | The time of day of P in Z. |
| `T±n` | The calendar date n days after (+) or before (−) T. |
| Working day | A Monday to Friday that is not one of the seeded holidays (both seeded shifts work Monday to Friday). |
| `WD+n` / `WD−n` | The n-th working day strictly after / before T (n ≥ 1). `WD−1` is the last working day before today, whatever weekday today is. |
| Adjusted to a weekday | If the date is a Saturday, use the following Monday; if a Sunday, the following Monday. Used only for holidays. |

## 2. Provisioning

### 2.1 The flow, step by step

| # | What the visitor sees | What the server does | Time budget |
|---|---|---|---|
| 1 | The landing page at `/`. Clicks "Try demo". | Nothing. The click handler stores a one-time "start" flag in `sessionStorage` and navigates to `/demo`. | instant |
| 2 | `/demo`. If this browser already holds a live demo session: the "ready" screen at once (step 6). If the start flag is present: the provisioning screen (2.2), and the flag is removed. Otherwise (a cold visit or a crawler): a short page with one "Try demo" button, which starts step 3 when clicked. No form of any kind. | `GET /api/v1/demo` to detect a live demo session. | under 200 ms |
| 3 | The provisioning screen's checklist starts advancing. | The page sends `POST /api/v1/demo` with body `{ "timeZone": "<browser zone>" }` and header `Idempotency-Key: <uuid>`, a random UUID created once per tab and kept in `sessionStorage` until a demo is ready. | request sent at once |
| 4 | Checklist lines tick on a client timer (2.2). The last line stays in progress until the server answers. | Runs the checks and the provisioning transaction (2.3). | server: 95th percentile at or under 3 s with two provisionings running at once on the hosted server |
| 5 | After 8 s with no answer, a line appears in the place kept for it: "Still working, this can take a few more seconds." After 20 s, the client stops waiting and shows "This is taking longer than it should." with a "Try again" button. | "Try again" resends the same request with the same idempotency key. If the first request finished in the meantime, the server returns that organization instead of creating a second one. | bounded at 20 s on the client; the server aborts the transaction at 20 s |
| 6 | The "ready" screen (2.4) with the three demo people. | Nothing until "Enter as ‹name›" is clicked. The session cookie set in step 4 already belongs to the HR Admin. | waits for the visitor |
| 7 | The chosen person's home page with the demo bar on top. | Choosing the HR Admin only navigates. Choosing either other person calls `POST /api/v1/demo/switch` (section 4) and then navigates. | under 300 ms |

| ID | Requirement |
|---|---|
| DEMO-01 | No demo is ever created by a page load or a link. Provisioning starts only from a user's click: "Try demo" on the landing page (through the one-time flag) or "Start new demo" on the landing page and "Try demo" / "Try again" / "Start over" / "Start new demo" on the demo pages. A crawler that follows links or renders `/demo` creates nothing. |
| DEMO-02 | Provisioning is one HTTP request and one database transaction. The visitor gets a complete demo organization or none; there is no half-built state, no background seeding task and no streamed progress. |
| DEMO-03 | The idempotency key is a UUID supplied in the `Idempotency-Key` header; a request without a valid UUID gets `400`. The key is stored on the demo organization (unique). A request whose key matches a live demo organization returns `200` with the same body as the original `201` and sets a session cookie for that organization's HR Admin; it does not count against any limit. A key that matches an expired organization that still exists answers `401` `demo.expired`, and the page starts again with a new key; a key whose organization has been deleted is treated as new. When the insert fails on the unique key because a concurrent request with the same key committed first, the server re-reads that organization and replies as a replay. |
| DEMO-04 | `POST /api/v1/demo` returns `404` when `Tenure__Demo__Enabled` is `false`. All `/api/v1/demo*` endpoints and the `/demo` pages do the same. |
| DEMO-05 | The server rejects a `timeZone` it cannot resolve by falling back to `UTC`, not by failing; the "ready" screen then says "Times are shown in UTC." |

### 2.2 The provisioning screen

Content, top to bottom:

- The heading "Setting up your workspace", on the stage of [10-interface.md](10-interface.md) UI-76.
- The checklist as a thought line: a turning star, "Generating…" with a running timer, and under it the lines so far, each arriving below the last, the one in work pulsing and the finished ones ticked; when all are done the label reads "Generated in ‹time›". Meanwhile the stage's wordmark fills with a wave as the lines finish. Every line is laid out from the start and the ones not reached are hidden, so the screen never grows. Eight lines of three or four words, with the real counts from the fixed dataset, so the screen stands about as tall as the "ready" screen after it:
  1. Creating 2 companies
  2. Hiring 40 people
  3. Adding 2 shifts
  4. Recording 60 attendance days
  5. Filing 40 leave requests
  6. Assigning 55 assets
  7. Opening 5 hiring cases
  8. Posting 8 announcements

| ID | Requirement |
|---|---|
| DEMO-06 | Lines 1 to 7 tick one at a time every 400 ms; line 8 stays "in progress" until the server answers, then all lines show done. If the server answers before line 7 ticks, the remaining lines tick at 100 ms intervals so the visitor still sees each one. |
| DEMO-07 | The checklist is a polite live region; each completed line is announced once. With `prefers-reduced-motion: reduce` the lines change state without animation. |
| DEMO-08 | The counts in the checklist, and the document outcome of 5.10 (3 waiting for verification, 2 rejected, 2 expiring, 1 expired, 15 required outstanding), are constants that match the fixed dataset; a test asserts that the seed creates exactly these numbers. |

### 2.3 What the server does

In this order:

1. Demo enabled (else `404`).
2. Idempotency: a live organization with this key exists → reply as DEMO-03.
3. Per-address limit (section 7): fewer than 3 successful provisionings from this address in the last 60 minutes, else `429`.
4. A provisioning slot: at most 2 provisionings run at once; up to 20 further requests wait, each for at most 15 s; else `503` with error code `demo.busy` and `Retry-After: 15`.
5. Global cap: fewer than 200 live demo organizations (demo flag set and expiry in the future), else `503` with `demo.capacity_reached` and `Retry-After` (section 7).
6. One transaction: create the Organization (name "Northstar Labs", demo flag on, expiry `P + 4 h`, the idempotency key, time zone Z, currency USD, the three demo people's ids) and the whole dataset of section 5.
7. Commit, record the address for the per-address limit, issue the HR Admin's session cookie (DEMO-26), reply `201`. Whether entering a demo person records a sign-in event is defined by [02-rules/dashboard-and-activity.md](02-rules/dashboard-and-activity.md) DASH-16 and [03-data-model.md](03-data-model.md) DM-37; this chapter adds nothing to it.

| ID | Requirement |
|---|---|
| DEMO-10 | The `201` body is `{ "expiresAt": "<UTC instant>", "people": [ { "person": "hrAdmin", "name", "jobTitle", "accountKind", "summary", "pictureUrl" }, … three entries in the order HR Admin, team lead, contributor ], "counts": { "people": 41, "departments": 6, "waitingForDecision": <int>, "attendanceDays": <int> } }`. `people` counts every employee record, the Ended one included (the checklist's "Hiring 40 people" is the 40 current people); `waitingForDecision` and `attendanceDays` are counted from the rows actually inserted. Enum values use the wire format of [05-architecture.md](05-architecture.md). |
| DEMO-11 | Provisioning inserts in bulk, one save per stage, with change tracking off. It hashes no password: no seeded user has a password (SEED-11). It writes no file: every seeded attachment points at a built-in sample file ([08-self-hosting.md](08-self-hosting.md), HOST-66). |
| DEMO-12 | Provisioning runs without an Organization in the request context and so uses the explicit system scope that [04-security.md](04-security.md) allows only in allow-listed places; every row it writes carries the new Organization's id. |
| DEMO-13 | The provisioning time is measured on the hosted server, with two provisionings running at once, before launch. If the 95th percentile is above 3 s, the attendance history is shortened first (60 to 40 days, changing checklist line 4 and the constants of DEMO-08); a binary bulk copy is the next step only if that is not enough. |
| DEMO-14 | The global cap is checked inside the provisioning slot, so with 2 slots it can be exceeded by at most one organization. This is accepted. |

### 2.4 The "ready" screen

- Heading "Your workspace is ready to use".
- "It will be deleted at 16:42 (in 4 hours)." The time is the expiry in the visitor's local time.
- The three people as one choice: under the line "Choose who to enter as.", a radio group of three rows, each with the person's picture, name and job title, in this order. The HR Admin is chosen first. Under the group, one button, "Enter as ‹first name›":

| Row | Name and title | Account | Sentence (`summary`, in the response only) | Button |
|---|---|---|---|---|
| 1 | Lina Haddad, Head of People | Admin, with compensation permission | "Sees the whole company: every approval waiting, everyone's pay, people, policies and settings. Mateo's conference expense is waiting for her." | Enter as Lina |
| 2 | Mateo Fernández, Engineering Lead, Platform | Employee with a team of 4 | "Runs the Platform team. Amara's leave request and attendance correction are waiting for him." | Enter as Mateo |
| 3 | Amara Okafor, Software Engineer, Platform | Employee | "Checks in, requests leave, files expenses and sees her own pay. Her leave request is waiting for Mateo." | Enter as Amara |

| ID | Requirement |
|---|---|
| DEMO-15 | The people's names, titles and pictures (`pictureUrl`) come from the `people` array of the response or of `GET /api/v1/demo`, never from hard-coded client text, so the server's dataset is the single source. |
| DEMO-16 | Opening `/demo` with a live demo session shows this screen again, with that person already chosen. |

## 3. The three demo people

| Key | Person | Account | What makes them useful |
|---|---|---|---|
| `hrAdmin` | Lina Haddad (#2), Head of People, People and Operations, reports to the chief executive | Admin, holds the compensation permission | Sees all three areas (Me, My team, Organization). Has two direct reports of her own. Every approval in the company is open to her. |
| `teamLead` | Mateo Fernández (#14), Engineering Lead, Platform, reports to the VP of Engineering | Employee | Sees Me and My team. Has four direct reports, one of whom is Amara. |
| `contributor` | Amara Okafor (#15), Software Engineer, Platform, reports to Mateo | Employee | Sees Me only. |

The numbers in brackets are roster numbers (section 5.2).

| ID | Requirement |
|---|---|
| DEMO-20 | The three people's user ids are stored on the demo organization row. "Which user is the team lead" is always read from that row, never from the client. |
| DEMO-21 | A second Admin exists (the chief executive, #1), so the HR Admin's own requests route to a manager like anyone else's and the "nobody approves their own request" rule is visible. |
| DEMO-22 | Inside a demo organization the three demo people cannot be the target of: End employment, Suspend access, changing their account kind, removing the compensation permission from the HR Admin, changing their email, or changing their manager. The API refuses with `403` and error code `demo.person_protected`; the interface hides these actions for them and shows "Not available for the demo people" where the action would be. Everyone else in the roster can be changed freely. This keeps the demo bar's switch working for the whole lifetime. |

## 4. Sessions, switching and the demo bar

### 4.1 Session

| ID | Requirement |
|---|---|
| DEMO-25 | A demo session is the ordinary session cookie of [04-security.md](04-security.md). There is no demo-only authentication scheme and no "view as" flag: the session always belongs to one real user, and every request is authorized as that user. |
| DEMO-26 | A demo session's access ends at the organization's expiry. The session cookie and its ticket carry a demo marker and expire 24 hours after the organization's expiry, without sliding ([04-security.md](04-security.md) SEC-42), so the browser still sends the cookie after the deadline. Every request made with a demo session checks the expiry against the clock; from the expiry onwards the API answers `401` with error code `demo.expired`, whether or not cleanup has run, and also when the organization has already been deleted (a ticket with the demo marker whose organization no longer exists). The exceptions are `GET /api/v1/instance`, `GET` and `POST /api/v1/demo`, `POST /api/v1/demo/start-over` and `DELETE /api/v1/session`: there an expired demo cookie is treated as absent and cleared, so "Start new demo" works from an expired tab ([04-security.md](04-security.md) SEC-10) |
| DEMO-27 | On `demo.expired` the web app shows `/demo/ended`: heading "This demo has ended", text "Demo workspaces are deleted after 4 hours. A new one takes a few seconds and has the same story.", and a "Start new demo" button (a user click, DEMO-01). |

### 4.2 Switching person

`POST /api/v1/demo/switch` with body `{ "person": "hrAdmin" | "teamLead" | "contributor" }` (enum values in the wire format of [05-architecture.md](05-architecture.md)).

| ID | Requirement |
|---|---|
| DEMO-28 | The endpoint requires a live session in a demo organization (else `403` `demo.only`). It takes the target user id from the organization row (DEMO-20), ends the current session, issues a new session cookie for the target user with the same expiry, and returns `204`. Whether the switch records a sign-in event is defined by DASH-16 and DM-37 (see step 7 of 2.3). Any other body is `400`. Switching to the current person is allowed and simply re-issues the session |
| DEMO-29 | After a switch the client clears its whole query cache, navigates to the target person's home page (the Admin home for the HR Admin, the employee home for the other two; paths in [05-architecture.md](05-architecture.md)), and announces "You are now viewing as ‹name›" through a polite live region. |
| DEMO-30 | Every tab re-reads the current user when it regains focus and reloads if the user changed, so a second tab never shows one person's data under another person's session. Because the server always authorizes against the current cookie, a stale tab can only ever act as the current person. |

### 4.3 The demo bar

A slim bar above the application shell, shown on every page of the signed-in application when the session's Organization is a demo organization, and never otherwise.

| Element | Content | Behaviour |
|---|---|---|
| Label | A green dot and "Live demo" ("Demo" on a phone) | Static, at the start of the bar. The sky art fades into the page over the 24 px under the bar, along an eased curve so the fade has no visible edge, as the sign-in scene does. |
| Current person | "Viewing as Lina Haddad · HR Admin", a filled `secondary` button with a chevron, centred in the bar | Opens a menu listing the other two people with name and role ("Mateo Fernández · Team lead", "Amara Okafor · Contributor"); choosing one switches (4.2). |
| Time left | A stopwatch icon and "Deleted in 3 h 40 min" | Computed from `expiresAt`, updated every minute; under 15 minutes it reads "Deleted in 12 min" in the warning style. It is not a live region. |
| Start over | "Start over" | Opens the standard confirmation dialog: "Start over? This deletes your workspace and everything you changed, and creates a fresh one." Confirm calls `POST /api/v1/demo/start-over` with a new idempotency key, then shows the provisioning screen. |

| ID | Requirement |
|---|---|
| DEMO-31 | Start over first checks the per-address limit, the slot and the cap exactly as a new provisioning. Only if all pass does it delete the current demo organization (the cleanup deletion of section 8) and provision a new one in the same request. If a limit refuses, the current demo is left untouched and the visitor sees the limit's message (section 7). A successful start over counts against the per-address limit. |
| DEMO-32 | The bar is keyboard reachable in tab order before the application's navigation, has `role="region"` with the label "Demo controls", is 64 px tall with its 40 px buttons 12 px from the top, bottom and end edges, and below `xl` collapses to "Demo · Lina · 3 h 40 min" with a menu holding the switch and Start over. |
| DEMO-33 | `GET /api/v1/demo` returns `{ "currentPerson", "people", "expiresAt", "changesLeft" }` for a live demo session and `404` otherwise; the bar is drawn from it. |

## 5. The dataset

### 5.1 Principles

| ID | Requirement |
|---|---|
| SEED-01 | The dataset is one fixed, hand-written fixture. Every visitor gets the same people, structure, requests and texts. Nothing is generated at random except row ids. No data-generation library is used. Two provisionings at different times produce the same data once ids and dates (as offsets from T) are normalised; a test asserts this |
| SEED-02 | Every date is defined in this chapter as an offset from T (calendar or working days, section 1), and every time of day is a wall-clock time in Z converted to UTC with Z's rules. Every fixed time of day in this chapter lies between 06:00 and 21:00 local, so none falls in a daylight-saving gap. Times defined relative to P (for example "P − 2 h") are exact instants and need no conversion. |
| SEED-03 | Nothing is seeded in the future. Every timestamp of something that happened (a creation, submission, approval, rejection, payment, verification, check-in, check-out, comment, like, praise, notification, audit entry, sign-in) is at or before P. Planned dates may be in the future: leave days, holidays, a start date, a last working day, an expiry date, a task due date, an offer's validity. A rule below that would put an event after P moves it to P minus one minute; a test asserts no event is after P. |
| SEED-04 | Email addresses are `<first>.<last>@northstarlabs.example`, lower case, letters folded to ASCII (á → a, ö → o), apostrophes and spaces removed (`patrick.obrien`, `fatima.elidrissi`, `jiahao.lim`, `min-jun.seo`). They need no per-organization part, because a work email is unique within its Organization only ([03-data-model.md](03-data-model.md)), so every demo organization can hold the same addresses. The `.example` top-level domain is reserved and never delivers mail |
| SEED-05 | Phone numbers use reserved fictional ranges: people of Northstar Labs, Inc. get `+1 202 555 01NN` and people of Northstar Labs International Ltd. get `+44 7700 900NNN`, where NN / NNN is the roster number padded with zeros. Postal addresses are invented and contain no real street number and street pair on purpose; use "100 Example Street" style lines. |
| SEED-06 | After provisioning, every invariant the rule chapters define holds for the demo organization (for example: no day has both a full-day approved leave and a check-in; every Active person has exactly one current shift; no request is decided by its own author; leave balances equal what the leave module computes from the seeded grants and requests; every approved expense has an approver who was allowed to approve it). A test provisions one demo organization and runs each module's invariant checks against it. |
| SEED-07 | Each module's seeder lives in that module's own feature folder; `Features/Demo/DemoSeedOrder.cs` runs them in order. Provisioning calls the organization factory with the demo profile (`IOrganizationFactory.CreateAsync(Demo)`, [05-architecture.md](05-architecture.md)). The demo profile creates only the Organization row, with the ids of the three demo people generated in advance (DEMO-20) and passed to every seeder in `DemoSeedContext`. The companies, people, accounts and shifts all come from the seeders, and no provisioning step of the `Minimal` profile runs, so the organization has exactly the two shifts of 5.2 and no "Standard" shift, and Lina is #2 `NSL-1002`, not a first employee joined today. The fixture data (roster, texts, offsets) lives in plain code or embedded data files next to each seeder, not in the database and not in configuration |
| SEED-08 | The three demo people have no seeded check-in or check-out on T, so the visitor can check in and out as any of them. |
| SEED-09 | Where this chapter names a state, field or setting that a rule chapter calls by another name, the rule chapter's name is used and the meaning here is kept. If a rule chapter forbids a state this chapter seeds, the seed changes to the nearest allowed state and this chapter is updated. |

### 5.2 The organization and the roster

| Setting | Value |
|---|---|
| Organization name | Northstar Labs |
| Time zone | Z (the visitor's) |
| Currency | USD |
| Employee numbers | prefix `NSL-`; roster number r gets `NSL-1000+r` (`NSL-1001` … `NSL-1056`, with the gaps listed under the roster); the counter continues at 1057 |
| Companies | **Northstar Labs, Inc.** (headquarters; code `INC`) and **Northstar Labs International Ltd.** (subsidiary; code `INTL`), both paying in US dollars |
| Departments | Engineering (15), Product and Design (4), Sales (9), Customer Support (6, the Ended #52 included), People and Operations (3), Finance (3); the chief executive has no department |
| Reporting tree | four levels: chief executive → department heads → leads → individual contributors |
| Shifts | "Day shift": Monday to Friday, 09:00–17:00, shortfall allowance 15 min (everyone except Customer Support below the head). "Late shift": Monday to Friday, 12:00–20:00, shortfall allowance 15 min (the people of roster #50–#56: #50, #51, #53, #56, and #52 until he left). Every person's assignment starts on their joining date. |
| Work locations (if the attendance model has them) | "Head office" for `INC`, "International office" for `INTL` |

The roster. "Joined" is a calendar offset from T, moved back to the previous Friday if it lands on a weekend. "Born" is given as `d / age`: the date of birth is `(T + d days) − age years` (29 February becomes 28 February). "Basic" is the monthly basic salary in US dollars. Everyone not marked otherwise is Active with an Employee account. The interface shows birthdays and work anniversaries as day and month only, never the year or the age (D66).

| # | Name | Job title | Department | Company | Manager | Account / status | Joined | Born | Basic |
|---|---|---|---|---|---|---|---|---|---|
| 1 | Sofia Lindqvist | Chief Executive Officer | — | INC | — | Admin, compensation permission | T−2190 | +97 / 60 | 18,500 |
| 2 | Lina Haddad | Head of People | People and Operations | INC | 1 | **HR Admin demo person**; Admin, compensation permission | T−1460 | −41 / 36 | 12,400 |
| 4 | Isabela Ferreira | Talent Acquisition Partner | People and Operations | INC | 2 | | T−610 | −77 / 29 | 6,900 |
| 7 | Imran Siddiqui | IT Support Specialist | People and Operations | INC | 2 | | T−830 | +171 / 62 | 5,900 |
| 8 | Hiroshi Yamamoto | Finance Director | Finance | INC | 1 | | T−2010 | −12 / 66 | 13,200 |
| 9 | Olga Ivanova | Senior Accountant | Finance | INC | 8 | | T−1380 | +44 / 64 | 7,800 |
| 10 | Kofi Asante | Compensation Analyst | Finance | INC | 8 | | T−720 | −98 / 55 | 6,900 |
| 13 | Rohan Mehta | VP of Engineering | Engineering | INC | 1 | | T−1900 | +66 / 52 | 14,800 |
| 14 | Mateo Fernández | Engineering Lead, Platform | Engineering | INC | 13 | **Team lead demo person** | T−1240 | −23 / 36 | 10,400 |
| 15 | Amara Okafor | Software Engineer, Platform | Engineering | INC | 14 | **Contributor demo person** | T−690 | +35 / 27 | 7,200 |
| 16 | Diego Romero | Senior Software Engineer, Platform | Engineering | INC | 14 | | T−1100 | −130 / 35 | 8,900 |
| 17 | Freya Nilsen | Junior Software Engineer, Platform | Engineering | INTL | 14 | | T−450 | +84 / 24 | 6,800 |
| 18 | Kwame Mensah | Site Reliability Engineer, Platform | Engineering | INC | 14 | | T−870 | 0 / 25 (birthday today) | 8,100 |
| 19 | Aisha Rahman | Engineering Lead, Web | Engineering | INC | 13 | joined exactly 3 years before T+3 (work anniversary this week) | (T+3) − 3 years | −60 / 33 | 10,100 |
| 22 | Rafael Costa | Frontend Engineer | Engineering | INC | 19 | | T−780 | +102 / 26 | 7,000 |
| 23 | Zeynep Arslan | Full-Stack Engineer | Engineering | INC | 19 | | T−350 | −115 / 28 | 7,100 |
| 24 | Oliver Bennett | Junior Frontend Engineer | Engineering | INC | 19 | recent joiner | T−6 | +12 / 23 | 5,200 |
| 25 | Jia Hao Lim | Engineering Lead, Data | Engineering | INC | 13 | | T−1500 | +27 / 33 | 10,300 |
| 26 | Ananya Krishnan | Data Engineer | Engineering | INTL | 25 | | T−640 | −70 / 55 | 7,400 |
| 27 | Jonas Weber | Senior Data Engineer | Engineering | INC | 25 | | T−1150 | +160 / 48 | 8,800 |
| 28 | Thandiwe Dlamini | Data Analyst | Engineering | INC | 25 | **Invited**, hired from candidate CA3; starts on the first working day on or after the next Monday after T | that Monday | −88 / 25 | 6,200 |
| 30 | Yuki Tanaka | Analytics Engineer | Engineering | INTL | 25 | | T−420 | −35 / 52 | 7,000 |
| 31 | Elena Rossi | Director of Product | Product and Design | INC | 1 | | T−1650 | +75 / 50 | 13,000 |
| 32 | Sana Qureshi | Design Lead | Product and Design | INC | 31 | | T−1190 | −140 / 32 | 9,800 |
| 33 | Leila Farahani | Product Designer | Product and Design | INC | 32 | | T−530 | +2 / 28 (birthday this week) | 7,000 |
| 36 | Camille Dubois | Senior Product Manager | Product and Design | INC | 31 | | T−1270 | −92 / 31 | 9,600 |
| 39 | Harpreet Sandhu | VP of Sales | Sales | INC | 1 | | T−1800 | +170 / 41 | 14,200 |
| 40 | Fatima Zahra El Idrissi | Sales Lead, International | Sales | INTL | 39 | | T−1120 | −8 / 58 | 9,700 |
| 41 | Min-jun Seo | Account Executive | Sales | INTL | 40 | | T−700 | +49 / 26 | 6,600 |
| 43 | Bogdan Ionescu | Account Executive | Sales | INTL | 40 | resignation waiting (X1) | T−900 | +90 / 31 | 6,500 |
| 44 | Nadia Kowalczyk | Sales Development Representative | Sales | INTL | 40 | had a resignation rejected (X4) | T−260 | −62 / 26 | 4,900 |
| 45 | Patrick O'Brien | Sales Lead, Americas | Sales | INC | 39 | | T−1330 | +18 / 58 | 9,900 |
| 46 | Grace Wanjiru | Account Executive | Sales | INC | 45 | — | T−820 | −110 / 32 | 6,600 |
| 47 | Ethan Brooks | Account Executive | Sales | INC | 45 | in notice period, last day `WD+5` (X2) | T−1040 | +146 / 33 | 6,700 |
| 48 | Valentina Ruiz | Sales Development Representative | Sales | INC | 45 | | T−330 | −30 / 23 | 4,900 |
| 49 | Maria Santos | Head of Customer Support | Customer Support | INTL | 1 | Day shift | T−1580 | +4 / 45 (birthday this week) | 11,200 |
| 50 | Arjun Nair | Support Team Lead | Customer Support | INTL | 49 | | T−1210 | −175 / 29 | 7,900 |
| 51 | Linh Nguyen | Support Specialist | Customer Support | INTL | 50 | | T−640 | +88 / 24 | 5,000 |
| 52 | Pedro Alves | Support Specialist | Customer Support | INTL | 50 | **Ended** (Resigned), last day T−35 moved back to a working day (X3); no picture | T−980 | +125 / 32 | 5,100 |
| 53 | Chloe Martin | Senior Support Specialist | Customer Support | INTL | 50 | | T−1060 | −72 / 40 | 5,800 |
| 56 | Kateryna Melnyk | Support Specialist | Customer Support | INTL | 50 | | T−470 | +29 / 63 | 4,900 |

Totals: 41 people; 39 Active (including #24, #43, #47), 1 Invited (#28), 1 Ended (#52); 28 at `INC`, 13 at `INTL`; Admins #1 and #2. The 40 current people (Active or Invited) are the head count.

Roster numbers 3, 5, 6, 11, 12, 20, 21, 29, 34, 35, 37, 38, 42, 54 and 55 have no person: the company was made smaller (40 current people instead of 55) without renumbering, so every `#NN` of this chapter keeps naming the same person, and the gaps in the employee numbers read like a real company's. A rule of this chapter written over a range of roster numbers skips a number that has no person.

| ID | Requirement |
|---|---|
| SEED-10 | The roster above, including every name, title and relation, was reviewed once by the maintainer (decision D53). All names are fictional, drawn from many nationalities, and must not belong to a known public figure; that review is the check. Changing a name changes only this table and the texts that mention it. A later review (the 40 drawn portraits, D83) swapped the names of #2 and #15 (Lina Haddad is now the HR Admin, Amara Okafor the contributor), renamed #25, #39 and #41 so their names suit their pictures, and set every age and a few titles to suit the faces. |
| SEED-11 | Every Active and Invited person has a user account of the kind in the table (Admin for #1 and #2, Employee for everyone else). No account has a password or a password hash. The Ended person cannot sign in ([02-rules/people.md](02-rules/people.md) PPL-82, [04-security.md](04-security.md) SEC-13) |
| SEED-12 | The organization's About page has invented content: the hero line "Northstar Labs builds tools that help small teams ship reliable software.", a two-sentence mission, three values ("Ship carefully", "Say it plainly", "Share the load"), four milestones (founded in the year of T − 7 years; International office opened T − 4 years; 100th customer T − 2 years; second support desk T−15), and three board members (Margit Halvorsen, Chair; Tunde Adeyemi; Priscilla Wong), all for the owner's review with the roster. |
| SEED-13 | Every current person of the roster (the 40 Active and Invited people) has a picture: the built-in sample `person-NN.jpg`, NN being the roster number padded to two digits (DEMO-44). The pictures are drawn portraits of invented people, cut to the head and shoulders at 256 × 256 px, one face per person and no face used twice; none shows a real person. The Ended person, #52, has no picture, so the interface shows his initials. Provisioning attaches them (DEMO-11 writes no file), so a new demo and a demo started over both show them. A person may still change or remove their own picture ([02-rules/people.md](02-rules/people.md) PPL-03) with a sample from the picker. |

### 5.3 Holidays, shifts and attendance

Two holiday sets ([02-rules/shifts-and-holidays.md](02-rules/shifts-and-holidays.md) keeps the multiplier on the set): **"Northstar holidays"**, multiplier 1.00, the 10 dates below, linked to both shifts; and **"Support desk holidays"**, multiplier 1.50, Founders' Day only, linked to the Late shift, so that work on Founders' Day on the Late shift counts at 1.50. Each date is adjusted to a weekday.

| Holiday | Date | Note |
|---|---|---|
| Wellness Day | T−52 | in the attendance history |
| Founders' Day | T−24 | also in "Support desk holidays" (1.50); three Customer Support people on the Late shift worked it |
| Community Day | T+4 | the holiday "coming up" on every home page; always within the next 7 days |
| Volunteer Day | T+38 | |
| Culture Day | T+73 | |
| Recharge Day | T+109 | |
| Family Day | T+151 | |
| Learning Day | T+198 | |
| Northstar Day | T+246 | |
| Quiet Day | T+301 | |

Holiday names are neutral on purpose: their dates move with T, so they cannot carry the name of a real public holiday.

Attendance is generated by rule, then overridden by the exceptions table.

| ID | Requirement |
|---|---|
| SEED-20 | **Window.** For each person with status Active or Ended, every working day D from the later of T−60 and their joining date up to the earlier of WD−1 and their last day gets one day record with one check-in and one check-out, except the days listed in SEED-22 and the person's approved full-day leave days. Holidays have no records except the holiday work in the exceptions table. |
| SEED-21 | **Times.** With s = the start of the person's shift, r = roster number and i = the number of calendar days between D and T: check-in = s − 20 min + ((7·r + 13·i) mod 41) min; check-out = check-in + 8 h + ((11·r + 5·i) mod 31) min. Every regular day is therefore a full day. On a day with an approved half-day leave the person works the other half: morning leave → check-in at s + 4 h + ((7·r + 13·i) mod 11) min and check-out 4 h 5 min later; afternoon leave → the normal check-in and check-out 4 h 5 min later. |
| SEED-22 | **Exceptions** (they replace the rule for that person and day). |

| Person | Day | What is seeded | Shows as |
|---|---|---|---|
| #15 Amara Okafor | WD−3 | check-in 09:02, no check-out; correction C1 waiting | Incomplete |
| #22 Rafael Costa | WD−1 | check-in 08:51, no check-out, no correction | Incomplete |
| #47 Ethan Brooks | WD−9 | nothing | Absent |
| #43 Bogdan Ionescu | WD−14 | nothing | Absent |
| #56 Kateryna Melnyk | WD−20 | nothing | Absent |
| #48 Valentina Ruiz | WD−5 | nothing | Absent |
| #36 Camille Dubois | WD−1 | nothing | Absent |
| #33 Leila Farahani, #44 Nadia Kowalczyk | WD−2 | nothing | Absent |
| #30 Yuki Tanaka | WD−3 | nothing | Absent |
| #9 Olga Ivanova | WD−4 | nothing | Absent |
| #22 Rafael Costa | WD−11 | 09:05–13:25 | Half day |
| #26 Ananya Krishnan | WD−6 | 08:58–13:28 | Half day |
| #46 Grace Wanjiru | WD−17 | 09:10–13:25 | Half day |
| #51 Linh Nguyen, #53 Chloe Martin, #56 Kateryna Melnyk | Founders' Day | 12:00–18:00 | Holiday, "6 h × 1.50" |
| #53 Chloe Martin | WD−8 | check-out 20:10 after an approved correction C4 (original check-out 18:40 removed and kept in C4's history) | Full day |
| #10 Kofi Asante | WD−13 | check-in 08:45 after an approved correction C5 (original 10:12 kept in C5's history) | Full day |

| ID | Requirement |
|---|---|
| SEED-23 | **Today.** If T is a working day: for each Active person other than the three demo people and anyone on full-day leave on T, a check-in on T is seeded when its computed time (SEED-21 with i = 0) is at or before now-local, and a check-out when that is also at or before now-local. If T is a Saturday, Sunday or holiday, nothing is seeded on T. |
| SEED-24 | The seeded data therefore shows sensible states at any hour: on a weekend or holiday every home page shows a day off (and the holiday's name), the last working day is complete for everyone except the two Incomplete days above, and nobody is "away today"; on a working day before 08:40 local nobody has checked in yet; during the day the people whose time has come are checked in; after about 17:30 most day-shift people are checked out. |
| SEED-25 | A full-day approved leave and check-ins never share a day; a check-in is never seeded on a day before the person joined or after their last day; the Invited person has no attendance. |

### 5.4 Leave

Policies (setting names as in [02-rules/leave.md](02-rules/leave.md)): **Annual leave** (paid; 20 days a year, accrual `Yearly`, granted `StartOfPeriod`, reset `Yearly`, carry-forward cap 5), **Sick leave** (paid; 1.0 day a month, accrual `Monthly`, granted `EndOfPeriod`, reset `Yearly`, no cap), **Unpaid leave** (unpaid; no balance). Balances and entitlements are stored with two decimals as the leave rules define; requests are in whole or half days. Each gets a different colour from the fixed set of eight. Every Active person is in all three. Balances are granted for the current leave year as the leave rules compute them (a proportional grant for people who joined this year); when a seeded request falls in the previous calendar year, the previous year's grant is seeded too. Two manual adjustments, each an absolute balance from a date: #16 Diego Romero's Annual balance is 12.00 from the later of WD−20 and 1 January of the current year ("On-call weekends, agreed with Mateo"); #51 Linh Nguyen's Annual balance is 6.00 from 1 January of the current year ("Correction of last year's carry-forward"). The seeder checks both values against the seeded requests so that SEED-31 holds. If a seeded paid request would exceed the balance available on its date (possible early in a year for monthly sick leave), the seeder adds an adjustment at the start of that year so that it fits, with the note "Opening balance agreed at hire".

The 18 named requests (half days are 0.5; "by" is the decider; times are local):

| ID | Person | Policy | Days | State | Submitted | Decided | Note |
|---|---|---|---|---|---|---|---|
| L1 | #15 Amara | Annual | WD+6, WD+7 | **Waiting** for #14 Mateo | WD−1 10:12 | — | "Family visit". The contributor's request the team lead decides. |
| L2 | #23 Zeynep | Annual | WD+9 to WD+11 | **Waiting** for #19 Aisha | WD−2 15:40 | — | Overlaps L4 in the Web team calendar. |
| L3 | #41 Ahmed | Annual, afternoon | WD+3 (0.5) | **Waiting** for #40 Fatima | WD−1 09:05 | — | Shows a half day. |
| L4 | #22 Rafael | Annual | WD+10 to WD+12 | Approved | WD−7 11:00 | WD−5 by #19 | |
| L5 | #27 Jonas | Annual | WD−1 to WD+2 | Approved | WD−14 | WD−12 by #25 | On leave today when T is a working day. |
| L6 | #51 Linh | Sick | T if a working day, else WD−1 | Approved | that day 07:30, or P − 2 h if that is earlier | 30 min after submission by #50 | On leave today when T is a working day. |
| L7 | #15 Amara | Annual | WD+18 to WD+20 | Approved | WD−12 | WD−10 by #14 | "Trip next month". |
| L8 | #15 Amara | Annual, afternoon | WD−8 (0.5) | Approved | WD−13 | WD−11 by #14 | She worked the morning (SEED-21). |
| L9 | #15 Amara | Sick | WD−27 | Approved | WD−27 07:40 | WD−27 09:15 by #14 | |
| L10 | #14 Mateo | Annual | WD+25 to WD+29 | Approved | WD−8 | WD−6 by #13 | The team lead's own leave, decided by his manager. |
| L11 | #14 Mateo | Annual | WD−33, WD−32 | Approved | WD−40 | WD−38 by #13 | |
| L12 | #2 Lina | Annual | WD+14, WD+15 | Approved | WD−10 | WD−9 by #1 | The HR Admin's own leave, decided by the chief executive. |
| L13 | #2 Lina | Sick | WD−19 | Approved | WD−19 07:50 | WD−19 08:30 by #1 | |
| L14 | #16 Diego | Annual | WD−16 to WD−14 | Approved | WD−22 | WD−21 by #14 | |
| L15 | #17 Freya | Unpaid | WD−22 | Approved | WD−26 | WD−25 by #14 | |
| L16 | #18 Kwame | Annual | WD+4 | Rejected | WD−4 | WD−3 by #14 | Reason: "Release week. Can we move this to the week after?" |
| L17 | #56 Kateryna | Unpaid | WD+8 to WD+12 | Approved | WD−6 | WD−4 by #50 | |
| L18 | #48 Valentina | Annual | WD−40 to WD−38 | Cancelled by Valentina while waiting | WD−46 | cancelled WD−45 | |

| ID | Requirement |
|---|---|
| SEED-30 | **22 further approved Annual requests**, one for each of roster numbers 4, 7, 8, 9, 10, 13, 19, 25, 26, 30, 31, 32, 33, 36, 39, 40, 44, 45, 46, 49, 50, 53. Length 1 + (r mod 3) working days. Odd r: starts at WD−(10 + (7·r mod 40)); even r: starts at WD+(5 + (5·r mod 30)). Submitted 6 working days before the start (or WD−(1 + r mod 10) for a future start), decided one working day after submission by the person's manager. If any day of the range collides with a day in SEED-22, a named request of the same person or a holiday, the start moves forward one working day until it does not. |
| SEED-31 | Waiting requests reserve balance and decided requests consume it exactly as the leave rules say; the seed writes balances that match (SEED-06). No seeded request exceeds the available balance. |

### 5.5 Attendance corrections

| ID | Person | For day | Change asked | State | Decided |
|---|---|---|---|---|---|
| C1 | #15 Amara | WD−3 | add check-out 17:35; reason "Forgot to check out after the release call." | **Waiting** for #14 Mateo (submitted WD−2 09:20) | — |
| C2 | #15 Amara | WD−15 | check-in to 09:00 | Rejected WD−14 by #14 | Reason: "The recorded time matches the stand-up attendance, so it stays." |
| C3 | #43 Bogdan | WD−4 | check-in to 08:30; reason "Client call from home before coming in." | **Waiting** for #40 Fatima (submitted WD−3 16:10) | — |
| C4 | #53 Chloe | WD−8 | check-out to 20:10 | Approved WD−7 by #50 | |
| C5 | #10 Kofi | WD−13 | check-in to 08:45 | Approved WD−12 by #8 | |

### 5.6 Compensation

| Component | Kind | Amount | Who has it |
|---|---|---|---|
| Housing allowance | earning, fixed | 1,500 for #1; 1,000 for heads, directors and VPs (#2, #8, #13, #31, #39, #49); 900 for leads (#14, #19, #25, #32, #40, #45, #50) | those people |
| Transport allowance | earning, fixed | 150 | everyone without the housing allowance |
| Pension contribution | deduction, percentage | 5 % of basic | everyone |
| Health insurance | deduction, fixed | 180 | everyone |
| Gym membership | benefit, fixed | 40 | everyone |

Every person's pay structure is the basic salary from the roster plus four components, set at provisioning. A benefit is not part of net pay, so the payslip preview for the current month shows, for example: Amara 7,200 + 150 = 7,350 earnings, 360 + 180 = 540 deductions, net 6,810; Mateo 10,400 + 900 = 11,300, 520 + 180 = 700, net 10,600; Lina 12,400 + 1,000 = 13,400, 620 + 180 = 800, net 12,600. If [02-rules/compensation-and-loans.md](02-rules/compensation-and-loans.md) computes the preview differently, that chapter wins and these examples change with it. No pay runs, pay periods or past payslips are seeded; none exist in the product.

### 5.7 Loans

Loan types: "Salary advance" and "Personal loan". Status only, no instalments.

| ID | Person | Type | Amount | Status | Dates |
|---|---|---|---|---|---|
| LN1 | #48 Valentina | Salary advance | 1,200 | **Waiting** (Admin decides) | requested WD−3; reason "Moving costs" |
| LN2 | #53 Chloe | Personal loan | 4,000 | Approved, not yet paid out | requested WD−9, approved WD−5 by #2 |
| LN3 | #15 Amara | Salary advance | 1,500 | Paid out | requested WD−17, approved WD−15 by #2, paid out WD−12 |
| LN4 | #2 Lina | Personal loan | 6,000 | Paid out | requested T−200, approved T−198 by #1 (an Admin's own loan is decided by another Admin), paid out T−195 (each moved back to a weekday) |
| LN5 | #14 Mateo | Personal loan | 3,000 | Completed | requested T−320, approved T−318, paid out T−315, completed WD−35 |
| LN6 | #56 Kateryna | Salary advance | 2,500 | Rejected | requested WD−20, rejected WD−18 by #2: "Above the salary-advance limit for your length of service." |

### 5.8 Expenses

Categories with custom fields: **Travel** (Destination, text, required; Trip purpose, text), **Equipment** (Vendor, text, required), **Meals and entertainment** (Attendees, number, required).

| ID | Person | Category | Title and items | Total | State |
|---|---|---|---|---|---|
| E1 | #14 Mateo | Travel (Destination "Lisbon", purpose "Platform engineering conference") | Flight 612.40 (receipt-flight.pdf); Hotel, 3 nights 684.00 (receipt-hotel.png); Conference registration 190.00 (receipt-generic.pdf) | 1,486.40 | **Waiting** for #13 Rohan or an Admin; submitted WD−2 14:05. The team lead's expense the HR Admin decides. |
| E2 | #16 Diego | Equipment (Vendor "KeyWorks") | Mechanical keyboard 149.00 | 149.00 | **Waiting** for #14 Mateo; submitted WD−1 |
| E3 | #44 Nadia | Meals and entertainment (Attendees 4) | Client dinner 236.50 | 236.50 | **Waiting** for #40 Fatima; submitted WD−3 |
| E4 | #7 Imran | Equipment (Vendor "PowerHub") | Replacement laptop charger 79.00 | 79.00 | **Waiting** for #2 Lina; submitted WD−1 |
| E5 | #15 Amara | Equipment (Vendor "DockPoint") | USB-C dock 129.99 | 129.99 | Approved WD−4 by #14, awaiting payment |
| E6 | #30 Yuki | Travel (Destination "Rotterdam", purpose "Data meetup") | Train 84.20 | 84.20 | Approved WD−3 by #25, awaiting payment |
| E7 | #15 Amara | Meals and entertainment (Attendees 5) | Team lunch after the release 96.00 | 96.00 | Paid WD−20 by #2 (approved WD−23 by #14) |
| E8 | #14 Mateo | Travel (Destination "Partner office") | Train tickets 58.00 | 58.00 | Paid WD−30 by #2 (approved WD−32 by #13) |
| E9 | #41 Ahmed | Travel (Destination "Airport") | Taxi 45.00 | 45.00 | Rejected WD−9 by #40: "Duplicate of the claim filed the same day." |
| E10 | #45 Patrick | Meals and entertainment (Attendees 2) | Client lunch 310.00 | 310.00 | Rejected WD−12 by #39: "Above the per-person limit. Please resubmit with the attendee list." |
| E11 | #4 Isabela | Travel (Destination "Career fair") | Parking 32.00 | 32.00 | Rejected WD−28 by #2: "Covered by the event organiser." |
| E12 | #2 Lina | Travel (Destination "University career day") | Train and taxi 214.60 | 214.60 | Paid WD−18 by #1 (approved WD−21 by #1) |

| ID | Requirement |
|---|---|
| SEED-40 | **13 further paid claims**, one each for roster numbers 8, 9, 13, 25, 26, 27, 31, 32, 33, 36, 39, 40, 50. Category: r mod 3 = 0 Travel, 1 Equipment, 2 Meals and entertainment, with a fixed title per category ("Client visit", "Monitor arm", "Team breakfast") and required fields filled ("Client site", "DeskCo", 3). Amount = 40 + (37·r mod 400) + (r mod 100)/100 dollars, one item with a sample receipt. Submitted WD−(15 + r mod 30), approved one working day later by the manager (#1's reports by #1), paid two working days after that by #2. |

Totals: 25 claims; 4 waiting, 2 approved and awaiting payment, 16 paid, 3 rejected.

### 5.9 Assets

Categories and types: **Computers** (Laptop 14-inch, Laptop 16-inch), **Displays** (Monitor 27-inch, Monitor 32-inch), **Accessories** (Phone, Tablet, Headset, Docking station). Asset tags are `NSL-<type code>-<nnn>` (`LAP14`, `LAP16`, `MON27`, `MON32`, `PHN`, `TAB`, `HDS`, `DCK`).

| ID | Requirement |
|---|---|
| SEED-45 | 55 assets: 43 laptops (16-inch for Engineering and Product and Design, 14-inch for everyone else), 4 Monitor 27-inch, 2 Monitor 32-inch, 2 phones, 1 tablet, 2 headsets, 1 docking station. |
| SEED-46 | Assigned (48): one laptop to every Active person (39), assigned on their joining date (for #22 Rafael, his current laptop is the replacement of SEED-47, assigned WD−6); Monitor 27-inch to #15 Amara, #2 Lina and #32 Sana; Monitor 32-inch to #14 Mateo; phones to #14 Mateo ("on-call phone") and #49 Maria; headsets to #51 Linh and #53 Chloe; the docking station to #16 Diego. #47 Ethan, who leaves on WD+5, still holds his laptop: the asset to recover. |
| SEED-47 | Not assigned (7): 1 laptop, 1 Monitor 27-inch and the tablet Available; 1 Laptop 16-inch Under maintenance, previously #22 Rafael's, returned automatically WD−6 with the note "Keyboard replacement"; 1 Monitor 32-inch Under maintenance; 1 laptop Disposed (T−90, "End of life"); 1 laptop Lost (T−150, "Left in a taxi; reported to the insurer"). |

Totals: laptops 39 + 1 + 1 + 1 + 1 = 43; monitors 4 + 2 = 6; accessories 6. Assigned 48, Available 3, Under maintenance 2, Disposed 1, Lost 1; 55 in all.

### 5.10 Documents

Employee document folders and types: **Identity** (Passport: mandatory, has an expiry, custom fields "Passport number" and "Issuing country"; National ID card: optional, has an expiry), **Employment** (Employment contract: mandatory, no expiry; Degree certificate: optional, no expiry); every type needs a file and verification. Organization document folders: **Policies** (Leave policy, Code of conduct) and **Handbooks** (Employee handbook, Benefits overview), each a sample PDF.

| ID | Requirement |
|---|---|
| SEED-50 | 81 employee documents (with SEED-51), each pointing at a sample file: an Employment contract for every Active person (39, Verified on the joining date + 2 working days, by #2 or, for #2's own, by #1); a Passport for the people of roster numbers 1–23, 25–27, 29–39, 41 and 47 (27 people; Verified, expiry T + 400 + 17·r days) and one for #24 (see SEED-51); a Degree certificate for #9, #13, #15, #16, #25, #27, #31, #32, #36, #39, #40, #50 (Verified). |
| SEED-51 | Exceptions to SEED-50: #15 Amara's Passport expires T+21 and her Degree certificate is **Rejected** WD−6 by #2 ("The scan is cut off at the bottom. Please upload the full page."); #14 Mateo has a National ID card **Waiting** for verification (uploaded WD−1); #24 Oliver's Employment contract and Passport are **Waiting** (uploaded on his joining date); #41 Min-jun's Passport, expiry T−20, is **Rejected** WD−10 ("This passport has expired. Please upload your current one."); #53 Chloe has a National ID card Verified, expiring T+12; #47 Ethan's Passport expired at T−10. |

Result: 3 waiting for verification, 2 rejected, 2 expiring within 30 days (Amara, Chloe), 1 expired (Ethan), and 15 required outstanding ([02-rules/documents.md](02-rules/documents.md) DOC-32): a Passport for #28 and for #40, #43–#46, #48–#51, #53 and #56, who have none, for #41 (rejected) and for #47 (expired), and #28 Thandiwe's Employment contract.

### 5.11 Hiring

| ID | Candidate | Position | State |
|---|---|---|---|
| CA1 | Sebastián Herrera | Backend Engineer, Platform | Tasks created by #2: "Phone screen", feedback provider #4, done WD−8; "Technical interview", feedback provider #4, done WD−3; "Team interview", feedback provider **#14 Mateo** (assigned WD−3), open, due WD+2, so the team lead finds a feedback request under Me (D63); "Reference check", feedback provider #4, open, due WD+5. |
| CA2 | Noor Al-Sayed | Support Specialist | Offer released WD−2 by #2: basic 4,900 a month, start date WD+15, valid until WD+5. Waiting for the candidate's answer, which HR records. |
| CA3 | Thandiwe Dlamini | Data Analyst | Offer accepted (recorded WD−10 by #2) and hired WD−9, which created employee #28 in the Invited state. |
| CA4 | Hana Kobayashi | Account Executive, Sales (`INC`) | Offer released WD−6 by #2: basic 6,300 a month, start date WD+12, valid until WD+2. Accepted, recorded WD−3 by #2. Not hired yet, so "Hire" is available and creates employee `NSL-1057`. |
| CA5 | Matej Horvat | Support Specialist, Customer Support (`INTL`) | Offer released WD−12 by #2: basic 4,700 a month, start date WD+10, valid until WD−2. No answer was recorded, so the offer shows as Expired and allows only Delete ([02-rules/hiring.md](02-rules/hiring.md) HIRE-24). |

### 5.12 Exits

| ID | Person | Kind | State |
|---|---|---|---|
| X1 | #43 Bogdan | Resignation, filed by him WD−2, requested last day WD+20, reason "Relocating abroad" | **Waiting** (Admin decides) |
| X2 | #47 Ethan | Resignation, filed WD−17, approved WD−15 by #2 | Approved; last day WD+5; still holds a laptop |
| X3 | #52 Pedro | Resignation, filed T−70, approved T−68 by #2 | Ended on his last day (T−35) |
| X4 | #44 Nadia | Resignation, filed by her WD−30, requested last day WD+15, reason "Offer from another company" | Rejected WD−28 by #2, reason "Talked it through with Nadia and her lead: she stays and moves to the enterprise accounts team." Nothing changed on her record. |

Two comments on #47 Ethan's profile by #2 ("Exit interview booked for the day before his last day." and "Laptop to be returned on the last day."), and one on the `INTL` company record by #1 ("Second support desk opened this month.").

### 5.13 Announcements and praise

All eight announcements are posted by Admins. Six go to everyone; A6 goes to the company `INTL` and A8 to the department Product and Design, so the live audience rule can be seen (Amara and Mateo, at `INC` in Engineering, see neither). Comments and likes come from people in each announcement's audience.

| ID | Posted | By | Title | Comments and likes |
|---|---|---|---|---|
| A1 | P − 2 h | #2 | "Community Day on ‹date of Community Day›: the office is closed" | 2 comments, 9 likes |
| A2 | WD−1 10:00 | #1 | "Welcome Oliver Bennett to the Web team" (mentions #24) | 6 comments including one reply, 14 likes |
| A3 | WD−3 11:30 | #2 | "Wellness stipend: how to claim it" | 3 comments, 7 likes |
| A4 | WD−6 16:00 | #1 | "All-hands recap" | 4 comments; one by #14: "Shout-out to @Amara Okafor for the zero-downtime migration." (mentions #15); 18 likes |
| A5 | WD−10 09:15 | #2 | "Leave policy update: carry forward up to 5 days" | 2 comments, 6 likes |
| A6 | WD−15 12:00 | #1 | "Northstar Labs International opens a second support desk" | 5 comments, 11 likes |
| A7 | Founders' Day + 1 working day, 09:30 | #2 | "Thank you to the support team who worked on Founders' Day" | 3 comments, 15 likes |
| A8 | WD−35 14:00 | #1 | "Planning week dates" | 1 comment, 4 likes |

| ID | Requirement |
|---|---|
| SEED-55 | 30 praise messages over the last 40 working days. Four are named: #14 → #15 WD−4 "Zero-downtime database migration. Calm, careful, done."; #2 → #14 WD−2 "Thanks for running the incident review so clearly."; #15 → #18 WD−7 "Thanks for pairing on the deploy scripts."; #1 → #2 WD−12 "The new onboarding checklist is a big step up." The other 26: for k = 1..26, giver = roster number ((5·k) mod 56) + 1 and receiver = ((11·k + 3) mod 56) + 1, skipping to the next roster number (56 wraps to 1) while the number has no person, the person is not Active, or giver equals receiver; posted WD−(1 + (2·k mod 40)) at 11:00; message from a fixed list of eight sentences in order k mod 8. Nobody praises themselves. |

### 5.14 Notifications, activity and audit

| ID | Requirement |
|---|---|
| SEED-60 | Each demo person has exactly 6 unread notifications, each linking to the item it names, plus 4 read ones older than WD−5. Recipients follow [02-rules/notifications.md](02-rules/notifications.md) (a request with a manager notifies that manager; Admin-only requests notify the Admins). Lina: E4 waiting (from her report Imran), praise from #1, the new announcement A2, X1 waiting, Mateo's National ID card waiting for verification, LN1 waiting. Mateo: L1 waiting, C1 waiting, E2 waiting, praise from #2, the candidate task "Team interview" assigned to him (CA1), L10 approved. Amara: praise from #14, the mention in A4, E5 approved, the Degree certificate rejected, LN3 paid out, the new announcement A1. Every item uses a notification kind that the notifications chapter defines, with its text |
| SEED-61 | Each demo person has three earlier sign-in events (WD−1 08:55, WD−3 09:02, WD−6 08:47). No device, browser or address is stored ([03-data-model.md](03-data-model.md) DM-37) |
| SEED-62 | Every seeded decision (approval, rejection, payment, verification, hire, offer release, cancellation, automatic asset return) has the audit-trail entry the rule chapters require, with the seeded actor and time, plus one entry "Demo organization created" at P by the system. #46 Grace's resignation, filed WD−30 and withdrawn by her WD−25, no longer exists as a record (a request withdrawn while Waiting is deleted); only its two audit events remain, the second being `exit-request.withdrawn` at WD−25 |

### 5.15 What each demo person finds

Every page a demo person can open shows seeded content. "Me" pages are open to everyone; "My team" pages to people with direct reports; "Organization" pages to Admins (see [01-product.md](01-product.md) for the areas and [05-architecture.md](05-architecture.md) for the routes). Pages whose purpose is to start something new (filing a resignation, requesting a loan) show the person's history in that module where one exists.

**Me pages**

| Page | Lina (HR Admin) | Mateo (team lead) | Amara (contributor) |
|---|---|---|---|
| Home | Check-in for today (not yet checked in); leave balance; Community Day coming up; birthdays (Kwame today, Leila and Maria this week) and Aisha's work anniversary, as day and month only (D66); the Waiting for you card with E4 (her report Imran's expense) | Check-in; balance; Community Day; the same birthdays and anniversary; three items waiting for him (L1, C1, E2) | Check-in (or "Not checked in yet — your shift starts at 09:00"); balance; Community Day; the same birthdays and anniversary; her waiting items (L1) |
| My attendance | Two months of full days, Founders' Day and Wellness Day as holidays, L13 sick day | Two months; L11 leave days | Two months; the Incomplete day WD−3 with C1 waiting; C2 rejected with its reason; the half day WD−8 (leave afternoon, worked morning); L9 sick day |
| Leave | Balances; L12 approved upcoming; L13 past | Balances; L10 approved upcoming; L11 past | Balances (yearly with carried-forward days, monthly sick leave); L1 waiting; L7 approved next month; L8 half day; L9 sick |
| Feedback requests | None assigned to her | CA1 "Team interview" for Sebastián Herrera, due WD+2, where he records his feedback (D63) | None assigned to her |
| Expenses | E12 paid; the button to file a claim (her approval queue is under Organization) | E1 waiting; E8 paid | E5 approved awaiting payment; E7 paid |
| Loans | LN4 Paid out | LN5 Completed | LN3 Paid out |
| Compensation (my pay and payslip preview) | Basic 12,400 and four components; this month's preview, net 12,600, with the gym benefit listed apart from net pay | Basic 10,400; preview net 10,600 | Basic 7,200; preview net 6,810 |
| My documents | Contract and Passport verified | Contract and Passport verified; National ID card waiting | Contract verified; Passport expiring in 21 days; Degree certificate rejected with the reason and "Replace" (pick a sample file) |
| My assets | Laptop, Monitor 27-inch | Laptop, Monitor 32-inch, on-call phone | Laptop, Monitor 27-inch |
| Resignation | No resignation of her own; the action to file one and the rule that it can be withdrawn while waiting | Same | Same |
| Profile | Own record with every field she may see and the editable contact details | Same, plus his four direct reports | Same, with Mateo as her manager |
| Directory and org chart | 40 people (Invited and Active); the four-level chart | Same | Same; directory cards show only the directory-card fields |
| Organization documents | Policies and Handbooks folders, four documents | Same | Same |
| About | The invented About page and board | Same | Same |
| Announcements | A1–A8 (an Admin sees all) with comments and likes; the composer | A1–A5 and A7; can comment, like and mention | A1–A5 and A7; her mention in A4 |
| Praise | All 30, including one she received from #1 | All 30, including one received from #2 and one he gave to #15 | All 30, including one received from #14 and one she gave to #18 |
| Notifications | 6 unread, 4 read (SEED-60) | Same | Same |
| Settings (personal) | Theme; the password section shows "Not available in the demo" | Same | Same |

**My team pages** (Lina and Mateo; Amara has none)

| Page | Lina | Mateo |
|---|---|---|
| Team approvals | E4 from #7 Imran waiting | L1 and C1 from Amara; E2 from Diego |
| Who is away | Today: nobody on her team; her reports' past and upcoming leave from SEED-30 | Today: nobody; upcoming: L7 |
| Team calendar | Her two reports' leave (SEED-30) | L1 (requested), L7, L8, L9, L14, L15 (L16 was rejected and is not shown) |
| Team members | #4 and #7 with today's status | #15 to #18 with today's status |

**Organization pages** (Lina only)

| Page | What she finds |
|---|---|
| Admin dashboard | Waiting for a decision: 3 leave, 2 attendance corrections, 4 expenses to approve and 2 to pay, 1 loan, 3 documents to verify, 1 resignation; away today (Jonas, Linh) on a working day; birthdays (Kwame today, Leila and Maria this week); Aisha's 3-year anniversary; Oliver joined 6 days ago; Thandiwe starts on her date; Community Day; head count 40 (39 registered, 1 not invited) by department and company; today's attendance so far |
| People | 41 people with every status: Active, Invited (#28), Ended (#52), notice period (#47); add a person; import (DEMO-45) |
| Companies, departments, org chart | 2 companies, 6 departments with head counts, the comment on `INTL` |
| Attendance | Everyone's days; the two Incomplete days; the four absences; three half days; holiday work on Founders' Day |
| Attendance corrections | C1 and C3 waiting; C2 rejected; C4 and C5 approved with the removed times in their history |
| Shifts | Day shift and Late shift with their assignments |
| Holiday sets | "Northstar holidays" (10 dates, 1.00) and "Support desk holidays" (Founders' Day, 1.50) |
| Leave policies, balances, requests | 3 policies; balances with the 2 manual adjustments; 40 requests with L1–L3 waiting |
| Compensation | 5 components; 41 pay structures; any person's payslip preview; she cannot change her own pay structure (D61) |
| Loans | 2 types; LN1 waiting, LN2 to pay out, LN3 and LN4 paid out, LN5 completed, LN6 rejected |
| Expenses | 3 categories; E1–E4 to decide; E5 and E6 to mark paid; history |
| Assets | 55 assets; Ethan's laptop to recover; Rafael's former laptop under maintenance; disposed and lost items with history |
| Documents | 3 waiting for verification; 2 expiring within 30 days; 1 expired; 18 required outstanding; organization folders to manage |
| Hiring | CA1 with tasks; CA2 waiting for an answer; CA3 hired; CA4 accepted, ready for "Hire"; CA5 with an expired offer |
| Exits | X1 waiting; X2 in notice period; X3 ended; X4 rejected |
| Announcements (manage) | The composer and A1–A8 |
| Audit trail | Every seeded decision (SEED-62) and her own actions as she makes them |
| Organization settings and About (edit) | Northstar Labs, Z, USD, employee-number settings; the About content |

### 5.16 Stories that cross people

These three paths must work end to end; each is one end-to-end test ([07-testing.md](07-testing.md)).

1. **Leave.** As Amara, open Leave: L1 waiting. Switch to Mateo: L1 in Team approvals; approve. Switch to Amara: L1 approved, her available balance lower by 2 days, a notification "Your leave request was approved".
2. **Expense.** As Mateo, open Expenses: E1 waiting. Switch to Lina: E1 in the Organization expense queue; approve, then mark paid. Switch to Mateo: E1 Paid with the paid date.
3. **Attendance.** As Amara, WD−3 shows Incomplete. Switch to Mateo, approve C1. Switch to Amara: WD−3 is a full day with check-out 17:35.

## 6. Isolation and what a demo organization cannot do

| ID | Requirement |
|---|---|
| DEMO-40 | A demo organization is an ordinary Organization. The Organization filter, authorization policies and the two-organization tests of [04-security.md](04-security.md) apply to it unchanged. There are no shared demo accounts: every visitor has their own Organization and their own users. |
| DEMO-41 | Whether an Organization is a demo organization is read only from its own row. Nothing the client sends and no instance setting changes it. |
| DEMO-42 | A demo organization never sends email. Invitation and reset links are still issued and shown to the Admin to copy, as on an instance without SMTP (`200` with `{delivery:"link", link, expiresAt}`, [08-self-hosting.md](08-self-hosting.md) HOST-72); the console `reset-link` command refuses demo users. Following such a link is refused (D62): the invitation preview (`POST /api/v1/invitations/preview`, D70) refuses a demo organization's token, and reset completion and invitation acceptance are refused with `403` `demo.feature_disabled`; the page explains that passwords are not set in the demo and offers "Back to the demo". Password sign-in and "Forgot password" give their normal answers, because they look only in the non-demo organization ([04-security.md](04-security.md) SEC-40). Changing one's own password is refused with `403` `demo.feature_disabled` and shown with the note "Not available in the demo". Adding a person still works and creates them in the Invited state with a link to copy |
| DEMO-43 | A demo organization accepts no uploaded bytes. Every upload endpoint, called in a demo organization, refuses a file body with `403` `demo.uploads_disabled` and accepts instead the key of a built-in sample file (`sample/…`). Wherever the interface asks for a file (a receipt, a document, a profile picture, an offer document, an organization document), a demo organization shows a "Choose a sample file" picker listing the samples suitable for that field instead of the file input. |
| DEMO-44 | The built-in samples are: `passport.png`, `id-card.png`, `contract.pdf`, `certificate.pdf`, `offer-letter.pdf`, `receipt-flight.pdf`, `receipt-hotel.png`, `receipt-meal.png`, `receipt-generic.pdf`, `handbook.pdf`, `policy.pdf`, `avatar-1.png` to `avatar-4.png` (abstract patterns, not faces), the 40 `person-NN.jpg` of the current people of the roster (SEED-13; NN the roster number, so the numbers have the roster's gaps and there is no `person-52.jpg`; used by the seed only and never offered in a sample picker), and `new-hires.xlsx` for the employee import (DEMO-45). Each is created for this project and, except the roster's pictures, marked "SAMPLE" ([08-self-hosting.md](08-self-hosting.md), HOST-66). |
| DEMO-45 | Employee import in a demo organization reads only the built-in `new-hires.xlsx` (5 new people in two departments), through the normal preview and all-or-nothing import. |
| DEMO-46 | Exports (CSV and Excel) work in a demo organization; they are produced on the server and stored nowhere. |
| DEMO-47 | No human-verification step (no bot check, no challenge widget) runs before provisioning, and there is no setting for one. |

## 7. Limits

The demo is open to anonymous visitors on a small server whose database is shared. Each limit below bounds one resource; each is a few lines with the framework's rate limiter or a counter.

| ID | Limit | Value | Enforcement | What the visitor sees |
|---|---|---|---|---|
| DEMO-50 | New demos per visitor address | 3 in any 60 minutes (`Tenure__Demo__StartsPerAddressPerHour`) | Counts successful provisionings and successful start overs only, keyed on the address of HOST-96 in [08-self-hosting.md](08-self-hosting.md); held in memory (a restart forgets it). Idempotent replays do not count. | `429` `demo.address_limit` with `Retry-After` = seconds until the oldest of the three leaves the window. Page: "Several demos were started from your network recently. You can start another in 23 minutes." plus "Resume your demo" when this browser has a live one. |
| DEMO-51 | Live demo organizations | 200 (`Tenure__Demo__MaxLiveOrganizations`) | Count of demo organizations whose expiry is in the future, taken inside the provisioning slot. No eviction of existing demos. | `503` `demo.capacity_reached` with `Retry-After` = seconds until the earliest live demo expires (at least 60). Page, not an error: "Every demo workspace is in use right now. New ones open up as older ones are deleted. Try again in a few minutes." with a link to the self-hosting guide. The landing page's screenshot section may be reused here when it exists. |
| DEMO-52 | Provisionings at once | 2 (`Tenure__Demo__ConcurrentProvisionings`), up to 20 waiting, 15 s wait each | In-process concurrency limiter around steps 5–7 of 2.3. | `503` `demo.busy`, `Retry-After: 15`. "Lots of people are starting demos right now. Try again in a few seconds." with "Try again" (same idempotency key). |
| DEMO-53 | Writes per demo organization | 120 requests that change data per minute (`Tenure__Demo__WritesPerMinute`, [08-self-hosting.md](08-self-hosting.md); `0` turns the limit off, which only the test host does) | Rate limiter partitioned by Organization id, applied to `POST`, `PUT`, `PATCH`, `DELETE` in demo organizations only. | `429` `demo.rate_limited` with `Retry-After`; a toast "Slow down a little — try again in a few seconds." |
| DEMO-54 | Total changes per demo organization | 1,000 successful writes over its lifetime | The counter `demo_changes_used` on the demo organization ([03-data-model.md](03-data-model.md) DM-30), increased in the same transaction as the write, after the organization-row lock is taken; `changesLeft` in `GET /api/v1/demo`. The budget does not apply to `POST /api/v1/demo/start-over`, `POST /api/v1/demo/switch` or `DELETE /api/v1/session`, and they do not count against it. | After it is used up, every write returns `403` `demo.change_budget_used`; the demo bar shows "This demo has reached its limit of changes. Start over to keep exploring." and the app stays readable. |
| DEMO-55 | People per demo organization | 100 employee records | Checked on create, hire and import. | `422` `demo.people_limit`: "A demo workspace can hold up to 100 people." |
| DEMO-56 | Request body | 1 MB in demo organizations (there are no uploads) | Request size limit. | `413`. |
| DEMO-57 | Search engines | `noindex` | The `/demo` pages and every page of the signed-in application send `X-Robots-Tag: noindex, nofollow`; the landing page does not. | — |

Every error code and status in this chapter is an entry of the catalogue in [05-architecture.md](05-architecture.md) (`DemoErrors`); that chapter is the single list.

## 8. Lifetime, expiry and cleanup

| ID | Requirement |
|---|---|
| DEMO-60 | A demo organization's expiry is fixed at provisioning: P plus `Tenure__Demo__LifetimeHours` (4). It never moves, whatever the visitor does. A returning visitor after the expiry starts a fresh, identical demo. |
| DEMO-61 | Expiry is enforced on every request (DEMO-26), independently of cleanup, so a late or failed cleanup never extends access. |
| DEMO-62 | Cleanup is one background service inside the API process, started only when the demo is enabled: first run one minute after start, then every 15 minutes. Each run deletes demo organizations whose expiry has passed, oldest expiry first, one per transaction, until none remain or the run has lasted 60 seconds; each deletion is one `DELETE` of the Organization row; every Organization-owned table cascades from it ([03-data-model.md](03-data-model.md)). There are no files to remove, because a demo organization stores none. A failure is logged and the organization is picked up again by the next run; there is no retry bookkeeping. |
| DEMO-63 | Cleanup runs in the explicit system scope of [04-security.md](04-security.md) and never uses `TRUNCATE`. It logs one line per run with the number of organizations deleted and the duration, and nothing about their contents. |
| DEMO-64 | "Start over" deletes the current organization with the same deletion code before provisioning the new one (DEMO-31). |
| DEMO-65 | There is one replica of the API. If that changes, cleanup and the in-memory limits (DEMO-50, DEMO-52) must be revisited; this is stated in the code next to each. |

## 9. The landing page

The landing page is a page of its own ([10-interface.md](10-interface.md) UI-78, D84): it opens with a heading, one sentence on what the product covers, "Try demo" and "No sign-up. Deleted after ‹n› hours.", shows the product's real screens and what the demo holds, and ends with "Try demo" again. A visitor whose session is in a live demo gets "Start new demo" (start over, 2.1) and "Continue current demo" to their home instead of "Try demo"; anyone else sees only "Try demo".

| ID | Requirement |
|---|---|
| DEMO-70 | When `demoEnabled` is true (from `GET /api/v1/instance`, [08-self-hosting.md](08-self-hosting.md) HOST-50), `/` shows the landing page to everyone, signed in or not. It carries a "Try demo" action that behaves as step 1 of 2.1. It may be indexed by search engines. |
| DEMO-71 | When `demoEnabled` is false, there is no landing page: `/` redirects to `/setup` while setup is required, otherwise to the signed-in person's home page, otherwise to `/sign-in`. |
| DEMO-72 | The landing page describes the product honestly: it does not promise pay runs, payroll processing, loan disbursement or expense settlement, which the product records as workflow steps only. |
| DEMO-73 | An operator may count visits to the public demo pages (`/`, `/demo`, `/demo/ended`) in their own Umami by setting `DEMO_VISITS_URL` and `DEMO_VISITS_WEBSITE_ID` ([08-self-hosting.md](08-self-hosting.md)); unset, the default, nothing is sent. Each page view is one beacon with the path, query, title, language, screen size and referrer. No script from another host runs, nothing is stored in the browser, a visitor who sends Do Not Track is not counted, and no signed-in page reports anything. |

## Open points

None. The roster, candidates, board members and the three demo people are approved as written (D53, D69).
