# A demo organization per visitor

The public site lets anyone try Tenure without signing up. Each visitor gets their own temporary organization, generated on the spot and deleted automatically when its lifetime ends; the visitor picks one of three demo people on the provisioning screen and lands in the app already signed in. We chose this over the usual shared demo account because visitors can change anything without seeing or breaking each other's data, and because it exercises the multi-tenant isolation the product depends on, in public, on every visit.

## Considered Options

- **One shared demo organization, reset every night.** Simple, but visitors see each other's edits, a single visitor can wreck the demo until the next reset, and fixed public credentials invite abuse.
- **A shared read-only demo plus a private one on request.** Two code paths for one purpose.

## Consequences

Creating an organization must be fast and repeatable, so the generated dataset is part of the product and has tests. The system needs a cleanup job and limits on how many demo organizations one source can create.
