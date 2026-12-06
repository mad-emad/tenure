# Organization and structure

This chapter holds the business rules for the Organization itself and its settings (name, logo, time zone, currency, employee-number prefix), its companies, its departments, the reporting line between people and the org chart built from it, and the About page with its milestones and board members. Read it if you build the organization settings, companies, departments, the org chart or the About page, and before any module that reads the time zone, the currency or the reporting line.

Related chapters: the person record, employee numbers and the lifecycle are in [people.md](people.md); dates, time zones in general, money, deletion and audit entries in [cross-cutting.md](cross-cutting.md) (requirements `X-…`); the schema in [03-data-model.md](../03-data-model.md); who may call each endpoint in [04-security.md](../04-security.md); first-run setup, which creates the Organization, in [08-self-hosting.md](../08-self-hosting.md); the demo organization's content in [09-demo.md](../09-demo.md); approval routing in [01-product.md](../01-product.md).

## What this module is for

An Organization is the employer whose people and records live inside one isolation boundary. Inside it, people are grouped two ways: by **company** (the legal entity that employs them; every person belongs to exactly one) and by **department** (the team they work in; optional, and shared by all companies of the Organization, so "Engineering" is one department even when two companies employ engineers). Separately, each person may name one **reporting manager**; that line decides who approves whose requests and draws the org chart. The About page presents the Organization to its own people.

There are no business units, no designation (job-title) entity and no location entity. A job title is free text on the person ([people.md](people.md)). Out of scope: departments nested in departments, departments owned by a company, a department head field, matrix reporting (two managers), and more than one Organization per person.

## Entities in plain words

- **Organization**: name, logo, time zone, currency, employee-number prefix and the next employee number, and the About page texts (hero image, hero text, mission, values).
- **Company**: a legal entity of the Organization, with identification and address details and an optional parent company.
- **Department**: a named team of the Organization, with a description.
- **Reporting line**: on each person, an optional reference to another person of the same Organization who is their reporting manager.
- **Milestone**: a dated entry on the About page (year, title, description, optional image).
- **Board member**: a person shown on the About page (name, picture, board role). A board member is a display entry, not an employee record.

## Organization settings

| ID | Requirement |
|---|---|
| ORG-01 | Every record of the system except the Organization row itself belongs to exactly one Organization, and every person belongs to exactly one Organization. The Organization of a request is taken only from the signed-in session, never from a route, query string or body ([04-security.md](../04-security.md)). A self-hosted installation holds one Organization; the hosted demo holds many demo organizations. Application addresses carry no organization name or slug (`/admin/dashboard`, not `/<org>/admin/dashboard`). |
| ORG-02 | The Organization has a **name** (required, 1–100 characters after trimming). There is no slug. |
| ORG-03 | The Organization has a **time zone**: an IANA time-zone name (for example `America/New_York`), required, validated against the time-zone database the API runs with. It is chosen at setup ([08-self-hosting.md](../08-self-hosting.md)); a demo organization takes the visitor's time zone ([09-demo.md](../09-demo.md)). An Admin may change it later; the effect of a change is exactly X-08 (stored dates and instants are never rewritten; only future derivations and display change). Every "today", work date, leave day and month boundary in every module is derived from this one time zone (X-01, X-02). There is no time zone per company or per person. |
| ORG-04 | The Organization has a **currency**: an ISO 4217 code from the list allowed by X-11, required, chosen at setup. Every amount in the Organization is in it and no record carries its own currency (X-10). An Admin may change the currency only while the Organization holds no amount at all (no pay structure, offer, loan or expense). Otherwise the change is refused with 409 (`code` `currency_in_use`), because changing it would silently re-label existing amounts. The demo organization uses `USD`. |
| ORG-05 | The Organization has an **employee-number prefix** (1–10 characters, letters `A–Z`, digits and `-`, stored upper-case; default `EMP-`) and a **next employee number** (a positive integer, starting at 1). How numbers are allocated is [people.md](people.md) PPL-10 to PPL-13. An Admin may change the prefix; the change applies only to numbers allocated afterwards. Nobody may edit the next number directly. |
| ORG-06 | The Organization has an optional **logo** (one image attachment, X-60, X-61). In a demo organization the logo is chosen from the built-in samples (X-64). The logo appears in the sidebar header; with no logo the interface shows the Organization's name. |
| ORG-07 | Only an **Admin** may change the Organization's name, logo, time zone, currency and prefix. **Anyone signed in** may read the name, logo, time zone and currency (every screen needs them to format dates and amounts). Each change writes an audit event with the old and new value (X-45). |
| ORG-08 | The Organization has no default working week. Working days belong to each shift ([shifts-and-holidays.md](shifts-and-holidays.md) SHF-05). |

## Companies

| ID | Requirement |
|---|---|
| ORG-10 | A company has: **name** (required, 1–100 characters, unique within the Organization compared case-insensitively after trimming, X-82); legal name (0–200); identification number (0–100, for example a commercial registration number); logo (optional image attachment); country, state or region, city (each 0–100); address (0–200); postal code (0–20); type of business, sector, nature of business (each 0–100); date of establishment (optional date, not after today); optional **parent company**. A company has no currency (ORG-04). |
| ORG-11 | A parent company must be a company of the same Organization, must not be the company itself, and must not create a cycle: walking up the parent chain from the proposed parent must never reach the company being saved. A violation is refused with 422 (`code` `hierarchy_cycle`). The same helper checks the reporting line (ORG-31); it walks at most as many steps as there are rows, so a corrupt chain cannot loop forever. |
| ORG-12 | A company is **in use**, and its deletion is refused under X-32, while any person (in any lifecycle state, including Ended) belongs to it, while any company names it as parent, while any job offer names it, or while any leave-policy or announcement audience lists it. The refusal counts each kind. |
| ORG-13 | Every Organization has at least one company at all times: setup creates the first one ([08-self-hosting.md](../08-self-hosting.md)), and the person-creation form cannot be completed without choosing a company. Deleting the last company is refused even when nobody belongs to it (422, `code` `last_company`). |
| ORG-14 | Only an **Admin** creates, edits and deletes companies. **Anyone signed in** may read a company's name (it appears on profiles and filters); the full company record (identification, address, comments) is Admin-only. |
| ORG-15 | A company record carries comments: Admins may write internal notes on it under the rules of [people.md](people.md) PPL-70 to PPL-74, which apply to company comments unchanged. |
| ORG-16 | The company list is paged, sorted and searched on the server (X-20 to X-22): search matches name, legal name and identification number; default sort is name ascending; filter by parent company. Each row shows the number of people who belong to it whose employment has not ended. The list exports to CSV and Excel (X-51). There is no company spreadsheet import. |

## Departments

| ID | Requirement |
|---|---|
| ORG-20 | A department has a **name** (required, 1–100 characters, unique within the Organization, case-insensitive after trimming) and a description (0–500). It belongs to the Organization, not to a company, and has no parent and no head. |
| ORG-21 | A person belongs to at most one department. The department is optional. |
| ORG-22 | "Assign people" on a department sets that department on each chosen person in one transaction and writes one audit event per person whose department changed (old and new value). Choosing a person who already belongs to the department changes nothing for that person. Only people of the same Organization can be chosen. Moving people out of a department is done by assigning them elsewhere or by clearing the department on the person. |
| ORG-23 | A department is **in use**, and its deletion is refused under X-32, while any person (in any lifecycle state) belongs to it, any candidate or job offer names it, or any leave-policy or announcement audience lists it. |
| ORG-24 | Only an **Admin** creates, edits, deletes and assigns departments. **Anyone signed in** may read department names and the number of people in each (the directory and org chart show them). |
| ORG-25 | The department list is paged, sorted and searched on the server: search on name; default sort name ascending; each row shows the number of people whose employment has not ended. |

## The reporting line and "manager"

"Manager" is not a role and is never assigned. A person is a manager because, and only while, at least one other person names them as reporting manager. The Me / My team / Organization areas and the approval routing that use this fact are defined in [01-product.md](../01-product.md).

| ID | Requirement |
|---|---|
| ORG-30 | Each person has at most one **reporting manager**: another person of the same Organization. The field is optional. Only an **Admin** sets or changes it (on the person record, in employee import, or when ending a manager's employment, PPL-81). |
| ORG-31 | The reporting manager must not be the person themself and must not create a cycle: walking up from the proposed manager must never reach the person (422, `code` `hierarchy_cycle`, ORG-11's helper). An import is checked on the final state of all its rows together. |
| ORG-32 | The reporting manager must not be a person whose employment has ended (422, `code` `manager_ended`). A person in the Invited state may be named (they will approve once they activate). |
| ORG-33 | A person's **direct reports** are the people who name them as reporting manager and whose employment has not ended. Only direct reports count; a manager's manager is not the "manager of the person" for the reports two levels down. |
| ORG-34 | The access word **manager of the person** means the person's reporting manager, and it grants approval rights only while that manager's access is not suspended and their employment has not ended ([01-product.md](../01-product.md) PROD-13). Otherwise the person's requests are decided by the Admins as if they had no manager. An Admin can decide every "manager or Admin" request in all cases, except their own (X-42). |
| ORG-35 | Changing a person's reporting manager does not move requests that are already Waiting: from that moment the new manager may decide them and the old manager may not, because the rule is evaluated when the decision is made, not when the request was filed. |

### Org chart

| ID | Requirement |
|---|---|
| ORG-36 | The org chart is a tree of every person whose employment has not ended (Invited and Active), linked by reporting manager. A person with no manager, or whose manager's employment has ended, is a root. Each node shows the directory card fields only (name, job title, department, picture; [people.md](people.md) PPL-60) and the number of direct reports. |
| ORG-37 | **Anyone signed in** may open the org chart. It may be filtered by company and by department; a filter keeps matching people and draws a person whose manager is filtered out as a root. |
| ORG-38 | The org chart is built from one query of (person, manager) pairs and assembled in memory; it never issues one query per node. |

## About page

| ID | Requirement |
|---|---|
| ORG-40 | The About page shows, in this order: the hero image and hero text, the mission, the values, the milestones and the board members. **Anyone signed in** may open it; only an **Admin** edits any part of it. |
| ORG-41 | Hero text 0–2,000 characters; mission 0–4,000; values 0–4,000; each plain text (X-81). The hero image is one optional image attachment. A section whose text is empty is not shown. |
| ORG-42 | A milestone has a year (four digits, 1800 to the current year + 1), a title (1–200), a description (0–2,000) and an optional image. Milestones are listed by year ascending, then title. There is no fixed limit on their number; the page shows them all. |
| ORG-43 | A board member has a name (1–150), an optional picture and a board role: `Chairman`, `ViceChairman`, `Ceo`, `GeneralManager` or `Member` (labels "Chairman", "Vice chairman", "CEO", "General manager", "Member"). Board members are listed by that role order, then name. A board member is not linked to a person record. |
| ORG-44 | Milestones and board members are really deleted (X-31); nothing refers to them. |
| ORG-45 | In a demo organization the About page texts, milestones and board members are invented content and their images come from the built-in samples ([09-demo.md](../09-demo.md)). |

## Calculations

The only calculation in this module is the cycle check (ORG-11, ORG-31).

Worked example. People: Ana (no manager), Ben (manager Ana), Chen (manager Ben). An Admin tries to set Ana's manager to Chen. Walking up from Chen: Chen → Ben → Ana, which is the person being saved, so the change is refused with `hierarchy_cycle`. Setting Ana's manager to Dara (no manager) is accepted: Dara → (none).

## Edge cases

| Case | Expected result |
|---|---|
| A manager's employment ends while they still have direct reports. | "End employment" and exit approval list the direct reports and offer to choose a new manager for each ([people.md](people.md) PPL-81). Reports not reassigned keep their manager until the end date has passed, then their requests go to the Admins (ORG-34) and they become roots on the org chart. |
| A manager is suspended. | Their reports' Waiting requests are decided by the Admins; the suspended manager cannot decide them (ORG-34). Restoring access restores the right. |
| An Admin is also a manager. | They approve as Admin anyway; the reporting line still draws them in the chart. |
| The time zone is changed from `Europe/London` to `Asia/Dubai` at 21:00 London time. | Already stored work dates, leave days and instants stay as they are. The next check-in's work date is computed in `Asia/Dubai`, where it is already the next day ([attendance.md](attendance.md)). |
| An Admin deletes a department that a leave policy's audience lists, with nobody in it. | Refused (409 `in_use`, references `LeavePolicy: 1`); the Admin removes it from the audience first. |
| A company with only Ended people. | Still in use; cannot be deleted. |
| Two companies named "Northstar Labs" and "northstar labs ". | The second is refused (409 `conflict`, field `name`). |

## What a demo visitor must see working

- As the HR Admin: Organization settings showing the name, time zone, `USD` and the prefix; the two companies, one of them the parent of the other, each with its head-count; the departments with their head-counts; assigning someone to another department and seeing the head-counts change; an attempt to delete a company in use, refused with the count of people; the About page with milestones and board members, editable.
- As the team lead and the contributor: the org chart showing the team lead with about four direct reports and the contributor among them; the About page read-only; no access to company records or settings.

## Open points

- None.
