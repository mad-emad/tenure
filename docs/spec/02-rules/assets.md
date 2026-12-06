# Assets

This chapter specifies the organization's asset register: categories, types, assets, assigning an asset to a person and returning it, a status that always agrees with who holds the asset, and each asset's history. Implementers of the asset screens and endpoints read it in full; the exits implementer reads AST-40.

It relies on [cross-cutting.md](cross-cutting.md) for dates, lists, deletion, decisions and attachments.

## What it is for

Admins keep a list of the equipment the organization owns (laptops, phones, badges, vehicles), know who holds each item, and get it back when someone leaves. An employee sees what they hold.

Out of scope, deliberately: depreciation, purchase cost, maintenance schedules, requests by employees for equipment, and stock quantities (each asset is one physical item).

## Entities (in plain words; the schema is in [03-data-model.md](../03-data-model.md))

- **Asset category**: a broad group ("IT equipment", "Furniture").
- **Asset type**: a kind of item inside one category ("Laptop"), with an icon and a colour.
- **Asset**: one physical item: name, asset tag, description, category, type, purchase date, warranty end date, condition, status, current holder, photos.
- **Asset history entry**: one event in an asset's life (created, assigned, returned, status changed, condition changed), with the holder involved, the actor, the instant and an optional note.

## Categories and types

| ID | Requirement |
|---|---|
| AST-01 | A category has a name (1–100 characters, unique in the organization per X-82) and a description (0–500 characters). |
| AST-02 | A type belongs to exactly one category and has a name (1–100 characters, unique within its category per X-82), a description (0–500 characters), an icon from the application's fixed icon set and a colour from the fixed set of eight. |
| AST-03 | A category cannot be deleted while it has types or assets; a type cannot be deleted while any asset refers to it (X-32). |
| AST-04 | Admins create, edit and delete categories, types and assets and perform every action in this chapter. |

## Assets

| ID | Requirement |
|---|---|
| AST-10 | An asset has a name (1–100 characters), an asset tag (1–50 characters, unique in the organization per X-82, typed by the Admin, for example `LT-0042`), a description (0–500 characters), a category and a type (the type must belong to the category, otherwise a validation error), a purchase date (no later than today), an optional warranty end date (on or after the purchase date), a condition (`New`, `Good`, `Fair`, `Poor`, `Broken`), and 0 to 5 photos (X-60, X-61). |
| AST-11 | A new asset is `Available` with no holder. Creating it writes a "Created" history entry. |
| AST-12 | Editing an asset changes its descriptive fields (name, tag, description, category, type, dates, condition, photos). Editing never changes its status or holder; those change only through the actions in AST-20 to AST-27. A change of condition writes a "Condition changed" history entry with the old and new condition. |
| AST-13 | Deleting an asset is allowed in any status except `Assigned` (an asset someone holds is in use, X-32: return it first). Deleting removes its history and photos with it. Admins may select several assets and delete them in one action; that action is all-or-nothing and is refused, naming the held assets, if any selected asset is `Assigned`. |

## Status and holder

The status always tells the truth about the holder: an asset has a holder exactly when its status is `Assigned`. The database enforces this with a check constraint, so no code path can produce "Available but held" or "Disposed but still held".

| ID | Requirement |
|---|---|
| AST-20 | The statuses are `Available`, `Assigned`, `UnderMaintenance`, `Lost` and `Disposed` (labels: Available, Assigned, Under maintenance, Lost, Disposed). The holder is set if and only if the status is `Assigned`. |
| AST-21 | **Assign**: `Available` → `Assigned`, setting the holder to an employee whose employment has not ended (Invited or Active). An asset that is not `Available` cannot be assigned (409 `state_changed`); to move an asset from one person to another, return it, then assign it. Writes an "Assigned" history entry naming the holder; notifies the holder ([notifications.md](notifications.md)). |
| AST-22 | **Return**: `Assigned` → `Available`, clearing the holder. The Admin may set the condition at the same time and add a note (0–500 characters). Writes a "Returned" history entry naming the former holder (and a "Condition changed" entry if the condition changed). |
| AST-23 | **Send to maintenance**: `Available` or `Assigned` → `UnderMaintenance`. If the asset was held, it is returned automatically in the same action: the holder is cleared and the history gets a "Returned" entry naming the former holder, followed by the "Status changed" entry. |
| AST-24 | **Back from maintenance**: `UnderMaintenance` → `Available`. |
| AST-25 | **Mark lost**: `Available`, `Assigned` or `UnderMaintenance` → `Lost`, with the same automatic return as AST-23 when the asset was held. `Lost` is final. |
| AST-26 | **Dispose**: `Available`, `Assigned` or `UnderMaintenance` → `Disposed`, with the same automatic return as AST-23 when the asset was held. `Disposed` is final. |
| AST-27 | Every action is its own endpoint and a conditional update on the expected status (X-43). A "Status changed" history entry records the old and new status and the optional note (0–500 characters). |

### State machine

| From | Action | To | Holder after | History |
|---|---|---|---|---|
| — | Create | `Available` | none | Created |
| `Available` | Assign | `Assigned` | the chosen employee | Assigned (holder) |
| `Assigned` | Return | `Available` | none | Returned (former holder) |
| `Available` | Send to maintenance | `UnderMaintenance` | none | Status changed |
| `Assigned` | Send to maintenance | `UnderMaintenance` | none | Returned (former holder), Status changed |
| `UnderMaintenance` | Back from maintenance | `Available` | none | Status changed |
| `Available`, `UnderMaintenance` | Mark lost | `Lost` (final) | none | Status changed |
| `Assigned` | Mark lost | `Lost` (final) | none | Returned (former holder), Status changed |
| `Available`, `UnderMaintenance` | Dispose | `Disposed` (final) | none | Status changed |
| `Assigned` | Dispose | `Disposed` (final) | none | Returned (former holder), Status changed |

Every action is performed by an Admin.

## History

| ID | Requirement |
|---|---|
| AST-30 | Each asset has a history: every entry of AST-11, AST-12, AST-21 to AST-27, newest first, each with the instant, the actor, the holder involved (when there is one), the old and new status or condition, and the note. Admins see it on the asset. History entries cannot be edited or deleted on their own; they disappear only when the asset is deleted. |
| AST-31 | Each employee's profile (visible to Admins) lists the assets they hold now and, from the history, the assets they held before with the dates. |

## Who sees what, lists and summary

| ID | Requirement |
|---|---|
| AST-40 | Self sees the assets they hold now in the Me area (name, tag, type, condition, assigned since). They do not see the register, other people's assets or history. Managers have no asset view of their team. |
| AST-41 | The Organization asset list is paged, searchable by name and asset tag, filterable by status, category, type, condition and holder, and by "held by someone whose employment has ended" (the assets to recover after an exit, [exits.md](exits.md)); sortable by name, tag, purchase date and status. |
| AST-42 | The asset summary for Admins shows, computed on the server: **Total** = assets that are not `Disposed`; **Available**; **Assigned**; **Unavailable** = `UnderMaintenance` + `Lost` (with a tooltip "Under maintenance or lost"); and the number of assets per condition among assets that are not `Disposed`. |

**Worked example (AST-42).** 40 assets: 22 Assigned, 10 Available, 3 Under maintenance, 2 Lost, 3 Disposed. Total = 37, Available = 10, Assigned = 22, Unavailable = 5.

## Edge cases

| Case | Expected result |
|---|---|
| Assign an asset that is `Assigned` to someone else | 409 `state_changed`: return it first. |
| Assign to an employee whose employment has ended | Validation error on the holder. |
| Mark a held laptop lost | One action: the status becomes Lost, the holder is cleared, the history shows "Returned by Lina Haddad" then "Status changed: Assigned → Lost". |
| Any action on a `Lost` or `Disposed` asset | 409 `state_changed`: the status is final. Editing descriptive fields remains allowed. |
| Delete a held asset | 409 `in_use`: return it first. |
| A type from another category is chosen | Validation error on the type. |
| Employment of a holder ends | The asset stays `Assigned` to them and appears under "held by someone whose employment has ended" until it is returned. |

## What a demo visitor must see working

As the HR Admin: the register with assets in every status, assigning a laptop, returning one with a condition change, marking a held asset lost in one step and reading its history, the summary cards, and the "to recover" filter showing an asset held by someone who has left. As the contributor: "My assets" listing the laptop they hold.
