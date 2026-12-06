# Documents

This chapter specifies employee documents (document types grouped in folders, with custom fields; upload; verification; expiry worked out by the system; the list of missing and expiring documents) and organization documents (files the organization shares with everyone, in folders). Implementers of the document screens and endpoints read it in full.

It relies on [cross-cutting.md](cross-cutting.md) for dates (X-01 to X-08), lists, deletion, decisions, attachments (X-60 to X-64) and custom fields (X-70 to X-72).

## What it is for

An Admin defines which documents the organization keeps about its people ("Passport", "Employment contract", "Driving licence"), which of them everyone must provide, which need checking, and which expire. Employees upload their own documents; Admins verify or reject them and see at a glance what is missing, expired or about to expire. Separately, the organization publishes its own documents (handbook, policies, certificates) for everyone to read.

Out of scope, deliberately: versioning of a single document (a new upload is the history), e-signatures, reminders by email, and documents for candidates.

## Entities (in plain words; the schema is in [03-data-model.md](../03-data-model.md))

- **Document folder**: a group of document types ("Identity", "Contracts").
- **Document type**: a kind of employee document, in one folder, with four settings (mandatory, file required, verification required, has expiry date) and its own custom fields.
- **Employee document**: one upload by or for one employee, of one type: file, field values, expiry date, status, decision.
- **Organization document folder** and **organization document**: the organization's own shared files.

## Folders and types

| ID | Requirement |
|---|---|
| DOC-01 | A folder has a name (1–100 characters, unique in the organization per X-82) and a description (0–500 characters). A folder cannot be deleted while it contains types (X-32). |
| DOC-02 | A document type belongs to one folder and has a name (1–100 characters, unique in the organization per X-82), a description (0–500 characters) and four flags: **mandatory** (every employee must have a valid one), **file required** (an upload must include a file), **verification required** (an Admin must verify each upload) and **has expiry date** (each upload carries an expiry date). |
| DOC-03 | A type has 0 to 20 custom fields following X-70 to X-72. |
| DOC-04 | A type cannot be deleted while any employee document refers to it (X-32). |
| DOC-05 | Changing a type's flags applies to uploads made after the change; existing documents keep their status and expiry. In particular: switching "verification required" on does not send verified documents back to Waiting; switching "has expiry date" on does not invalidate documents without one. Switching "mandatory" on or off changes the missing list at once (DOC-31), because that list is computed when read. |
| DOC-06 | Admins create, edit and delete folders and types. Anyone signed in may read folders and types (to choose one when uploading). |

## Uploading an employee document

| ID | Requirement |
|---|---|
| DOC-10 | Self uploads documents for themselves; an Admin uploads documents for any employee whose employment has not ended. |
| DOC-11 | An upload names the type and carries: exactly one file (X-60, X-61) when the type has "file required", and zero or one file otherwise; values for the type's custom fields, validated per X-71 against the definitions loaded from the database; and an expiry date **exactly when** the type has "has expiry date". When the type has an expiry date the field is required and must be later than today (X-02); when it does not, an expiry date in the request is a validation error. |
| DOC-12 | The new document starts as `Waiting` when the type has "verification required", otherwise as `Verified` with no decider (shown as "Verified automatically"). |
| DOC-13 | An employee has at most one `Waiting` document per type (a partial unique index). A second upload of the same type while one is waiting is refused with 409 and the message "A document of this type is already waiting for verification." |
| DOC-14 | An upload of a type for which the employee already has a `Verified` or `Rejected` document is allowed and creates a new document (a renewed passport, a corrected scan). Earlier documents are kept as the history and are never changed by the new upload. |
| DOC-15 | Field values, file and expiry of an uploaded document cannot be edited. A correction is a new upload; a `Waiting` document can be withdrawn (DOC-25) and uploaded again. |

## Verification

| ID | Requirement |
|---|---|
| DOC-20 | A `Waiting` document is decided by **Admins only** (never a manager), and never by the employee the document belongs to (X-42). When no one other than that employee is an eligible decider, the upload is approved automatically under X-47. |
| DOC-21 | `Waiting` → `Verified` ("Verify"). Records who decided and when. |
| DOC-22 | `Waiting` → `Rejected` ("Reject"), with a required reason (1–500 characters) shown to the employee. Records who decided and when. |
| DOC-23 | `Verified` and `Rejected` are final: a decided document is never decided again. After a rejection, the employee (or an Admin) uploads a new document of that type (DOC-14). Both decisions are conditional updates (X-43). |
| DOC-24 | Notifications: a new `Waiting` document notifies every Admin except its owner; a decision notifies the owner ([notifications.md](notifications.md)). |
| DOC-25 | Deleting a document: an Admin may delete any document, in any status; the owner may delete their own document while it is `Waiting` (this is the withdraw of X-41) or `Rejected`, never a `Verified` one. Deleting removes its file and field values, and every deletion writes an audit event (X-34). |

### State machine

| From | Action | To | Who |
|---|---|---|---|
| — | Upload, type needs verification | `Waiting` | self, or Admin |
| — | Upload, type needs no verification | `Verified` (automatically) | self, or Admin |
| `Waiting` | Verify | `Verified` (final) | Admin, not the owner |
| `Waiting` | Reject | `Rejected` (final) | Admin, not the owner; reason required |
| `Waiting` | Withdraw | (deleted) | self |
| `Rejected` | Delete | (deleted) | self |
| any | Delete | (deleted) | Admin |

Interface labels: Waiting, Verified, Rejected.

## Expiry and the state of each type for each person

The system, not the browser, works out expiry from the stored expiry date and the organization's "today", so every viewer sees the same answer and no list has to be loaded in full.

| ID | Requirement |
|---|---|
| DOC-30 | A document with an expiry date is **expired** when its expiry date is earlier than today (the expiry date itself is the last valid day). It is **expiring** when today ≤ expiry date ≤ today + 30 days. Both are computed when read; nothing stores "expired". |
| DOC-31 | For each employee and each type, the **current document** is that employee's most recently uploaded document of that type. The employee's **state for the type** is: **Missing** when there is no document, or the current document is `Rejected`, or the current document is expired; otherwise **Waiting** when the current document is `Waiting`; otherwise **Verified**. A verified or waiting current document that is expiring also carries the flag **Expiring**. |
| DOC-32 | A mandatory type whose state is **Missing** for an employee whose employment has not ended is a **required document outstanding** for that employee. An expired document therefore makes the type required again. |
| DOC-33 | The Admin document view is one list with status tabs, all computed on the server and paged: **Waiting verification** (documents in `Waiting`), **Verified**, **Rejected**, **Expiring within 30 days** (current documents flagged Expiring, soonest first), **Expired** (current documents that are expired and not superseded, oldest expiry first) and **Required outstanding** (one row per employee and mandatory type per DOC-32). Each tab is searchable by employee name and number and filterable by folder, type, company and department. Only employees whose employment has not ended appear in Expiring, Expired and Required outstanding. |
| DOC-34 | Self sees, in the Me area, every type that applies to them with their state, the expiry date and their own documents' history; the mandatory types that are Missing are shown first, labelled "Required". |

**Worked example (DOC-30, DOC-31).** Today is 6 December 2026. Passport expiry 5 December 2026: expired, so the Passport type is Missing and, being mandatory, required outstanding. Driving licence expiry 6 December 2026: still valid today and expiring. Work permit expiry 5 January 2027: expiring (5 January is today + 30). Work permit expiry 6 January 2027: valid, not expiring.

## Who sees what

| ID | Requirement |
|---|---|
| DOC-40 | Self sees their own employee documents and can download their files. |
| DOC-41 | Admins see and download every employee document. |
| DOC-42 | A manager of the person does not see the person's documents. |

## Organization documents

| ID | Requirement |
|---|---|
| DOC-50 | An organization document folder has a name (1–100 characters, unique in the organization) and a description (0–500 characters). It cannot be deleted while it contains documents (X-32). |
| DOC-51 | An organization document belongs to one folder and has a name (1–200 characters), a description (0–1,000 characters), 1 to 10 files (X-60, X-61) and an optional expiry date. When it has one, the list shows "Expired" or "Expiring" by the rule of DOC-30; nothing else happens on expiry. |
| DOC-52 | Admins create, edit and delete organization folders and documents. Anyone signed in may browse them and download their files. |
| DOC-53 | The organization document list is paged, searchable by name, filterable by folder, and sortable by name, last updated and expiry date. |

## Edge cases

| Case | Expected result |
|---|---|
| Upload a type with "has expiry date" and no expiry | Validation error: expiry date required. |
| Upload with expiry date equal to today | Validation error: it must be later than today. |
| Upload of a type without expiry carrying an expiry date | Validation error: this type has no expiry date. |
| A required custom field contains only spaces | Validation error naming the field. |
| An Admin verifies a document that was just rejected by another Admin | 409 `state_changed`. |
| An Admin tries to verify their own document | 403 "You cannot decide your own request." |
| A verified passport expires overnight | Next morning it shows as expired, the Passport type is Missing for that person, and they appear under Required outstanding; nothing is written to the database. |
| A new passport is uploaded while the old verified one is still valid | Allowed; the new one becomes current (Waiting, if verification is required) and the old one stays in the history. |

## What a demo visitor must see working

As the HR Admin: the Waiting verification tab with seeded uploads, verifying one and rejecting one with a reason, the Expiring within 30 days and Required outstanding tabs populated by seeded dates relative to the day of provisioning, and the organization documents library. As the contributor: their documents, a rejected one with its reason, and uploading a replacement by picking a built-in sample file (X-64).
