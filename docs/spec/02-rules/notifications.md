# Notifications

This chapter specifies in-app notifications: every kind, what triggers it, who receives it, where it leads, and the list, unread count and mark-as-read. Every module implementer who emits a notification reads NTF-01 to NTF-08 and the row for their kind; the implementer of the bell and the notification list reads the whole chapter.

It relies on [cross-cutting.md](cross-cutting.md) for lists and transactions (X-45), and on the module chapters for the events themselves.

## What it is for

A person learns that something needs them (a request to decide, a task to give feedback on) or that something happened to them (a decision, an asset handed over, a mention, praise), and one click takes them to it.

Out of scope, deliberately: email or push delivery of notifications, a real-time channel (websockets, server-sent events), notification preferences and digests. Email that the system does send (invitations, password resets) is specified in [08-self-hosting.md](../08-self-hosting.md); a demo organization never sends email.

## Rules for every notification

| ID | Requirement |
|---|---|
| NTF-01 | A notification is a row added **in the same transaction** as the change it reports (X-45). If the change is not saved, no notification exists; if it is saved, its notifications are too. |
| NTF-02 | A notification stores: the organization, the recipient, its **type** (one of the kinds in the table below, a string enum), the **target** as an entity type and entity ID, the actor (the employee who caused it, or none for the system), a small set of display values captured at the time (for example the request title, the decision, the badge), the creation instant, and the read instant (empty until read). It stores **no URL or link text**. |
| NTF-03 | The frontend turns `(type, entityType, entityId)` into a route with **one typed function** that covers every type; the function's switch is exhaustive, so a new type that has no route fails the type check. No other code builds notification links. |
| NTF-04 | The notification text is produced by the frontend from the type and the stored display values (for example "Sara Ruiz approved your expense request "Client visit, Lisbon""). Names of people are read from the actor's current name. |
| NTF-05 | Nobody is notified about their own action: the actor is always removed from the recipients. |
| NTF-06 | Opening a notification marks it read and goes to its target. When the target no longer exists (withdrawn, deleted) or the recipient may no longer see it, the target page shows the standard "This item no longer exists or you no longer have access to it" message; the notification itself stays in the list. |
| NTF-07 | "Every Admin" as a recipient means every employee with the Admin account kind whose access is not suspended and whose employment has not ended, at the moment of the change. "The approvers" of a manager-or-Admin request means the person's manager when they have one (an ended or suspended manager counts as none, [organization.md](organization.md) ORG-34 and [exits.md](exits.md) EXIT-26), otherwise every Admin (the routing table in [01-product.md](../01-product.md)). Admins can always open the request from the Organization area even when they were not notified. |
| NTF-08 | A step taken automatically under X-47 produces no notification. |

## Kinds

| Type | Trigger | Recipients | Target (entity type → page) |
|---|---|---|---|
| `LeaveSubmitted` | A leave request is created `Waiting` ([leave.md](leave.md)) | The approvers (NTF-07) | `LeaveRequest` → the request in the approver's My team or Organization view |
| `LeaveDecided` | A leave request is approved or rejected | The requester | `LeaveRequest` → the request in Me |
| `LeaveCancelled` | An approver cancels approved future leave | The requester | `LeaveRequest` → the request in Me |
| `CorrectionSubmitted` | An attendance correction is created ([attendance.md](attendance.md)) | The approvers (NTF-07) | `AttendanceCorrection` → the correction in My team or Organization |
| `CorrectionDecided` | An attendance correction is approved or rejected | The requester | `AttendanceCorrection` → the day in My attendance |
| `ShiftAssigned` | A shift is assigned to a person, singly or in bulk ([shifts-and-holidays.md](shifts-and-holidays.md)) | Each person assigned | `ShiftAssignment` → My attendance, shift panel |
| `ExpenseSubmitted` | An expense request is created `Waiting` ([expenses.md](expenses.md)) | The approvers (NTF-07) | `ExpenseRequest` → the request in My team or Organization |
| `ExpenseDecided` | An expense request is approved or rejected | The person the request belongs to | `ExpenseRequest` → the request in Me |
| `ExpensePaid` | An expense request is marked paid | The person the request belongs to | `ExpenseRequest` → the request in Me |
| `LoanSubmitted` | A loan is created `Waiting` ([compensation-and-loans.md](compensation-and-loans.md)) | Every Admin | `Loan` → the loan in Organization |
| `LoanDecided` | A loan is approved or rejected | The loan's owner | `Loan` → the loan in Me |
| `LoanPaidOut` | A loan is marked paid out | The loan's owner | `Loan` → the loan in Me |
| `DocumentSubmitted` | An employee document is uploaded `Waiting` ([documents.md](documents.md)) | Every Admin | `EmployeeDocument` → the document in the Admin document view |
| `DocumentDecided` | A document is verified or rejected | The document's owner | `EmployeeDocument` → My documents |
| `AssetAssigned` | An asset is assigned ([assets.md](assets.md)) | The new holder | `Asset` → My assets |
| `ExitSubmitted` | An exit request is created `Waiting` ([exits.md](exits.md)) | Every Admin | `ExitRequest` → the request in Organization |
| `ExitDecided` | An exit request is approved or rejected | The filer (for a resignation, the leaver) | `ExitRequest` → the request (Me for a resignation, Organization for a termination) |
| `CandidateTaskAssigned` | A person becomes the feedback provider of a candidate task ([hiring.md](hiring.md)) | The feedback provider | `CandidateTask` → Feedback requests in Me |
| `AnnouncementPosted` | An announcement is published ([announcements-and-praise.md](announcements-and-praise.md)) | Everyone in its audience at that moment | `Announcement` → the announcement in the feed |
| `MentionedInAnnouncement` | A person is newly mentioned in an announcement or one of its comments | The mentioned person | `Announcement` → the announcement; for a mention in a comment, the display values carry `commentId` and the page scrolls to it |
| `MentionedInComment` | A person is mentioned in a comment on a company or employee record ([people.md](people.md), [organization.md](organization.md)) | The mentioned person | `Company` or `Employee` (the record the comment is on) → the record's comments; the display values carry `commentId` |
| `PraiseReceived` | Praise is given | The recipient | `Praise` → the recipient's own profile, praise section |

Rules that apply to the kinds:

| ID | Requirement |
|---|---|
| NTF-10 | Every kind above is emitted by its module in the same transaction as its trigger. A module never emits a kind that is not in this table; adding one means adding a row here, a value to the type enum and a case to the route function (NTF-03). |
| NTF-11 | A "submitted" kind notifies the people who can decide the request, as listed; a "decided" kind notifies the person the request belongs to, never whoever happened to file or edit it before. |
| NTF-12 | A termination's approval does not notify the leaving employee (EXIT-33). |

## The list, the unread count and marking read

| ID | Requirement |
|---|---|
| NTF-20 | `GET /api/v1/me/notifications` returns the signed-in person's notifications, newest first, paged per X-20 with a default page size of 20, with an optional filter `unread=true`. The response also carries `unreadCount`, the number of that person's unread notifications. |
| NTF-21 | `POST /api/v1/me/notifications/{id}/read` marks one notification read (setting the read instant once; repeating it changes nothing). `POST /api/v1/me/notifications/read-all` marks every unread notification of the signed-in person read. |
| NTF-22 | Every notification endpoint acts only on the signed-in person's own notifications; there is no recipient or organization parameter, and an ID belonging to someone else is answered with 404. |
| NTF-23 | Notifications are not deleted by the person. They are removed with their organization. |
| NTF-24 | The bell shows the unread count (capped at "99+") and a short list of the latest 10. It refreshes when the window regains focus, after the person navigates, and after any action of theirs that can produce or read notifications. There is no background polling faster than once a minute and no push channel. The sign-in and current-user responses do not carry notifications. |
| NTF-25 | The full notification page lists every notification with paging and the unread filter, and offers "Mark all as read". |

## Edge cases

| Case | Expected result |
|---|---|
| A team lead approves their report's expense | The report gets `ExpenseDecided`; the team lead gets nothing (NTF-05). |
| An expense is withdrawn after the manager was notified | The manager's notification remains; opening it shows "no longer exists" (NTF-06). |
| A person with no manager submits leave | Every Admin except the person receives `LeaveSubmitted`. |
| Someone joins a department after an announcement to it | They see the announcement in the feed (ANN-04) but receive no `AnnouncementPosted` for it. |
| An announcement edit adds two new mentions and keeps one old | Only the two new people are notified (ANN-21). |
| A notification ID of another person is marked read | 404. |

## What a demo visitor must see working

As the team lead: a `LeaveSubmitted` notification for the contributor's waiting leave that opens the request in My team. As the contributor: a decision notification after the team lead decides. As the HR Admin: `ExpenseSubmitted` for #7 Imran's expense (E4), and the team lead's expense (E1) in the Organization list, where any Admin can decide it. For every persona: the unread count, marking one read, and "Mark all as read".
