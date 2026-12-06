# Tenure

Tenure is an open-source, self-hostable HR management system. This glossary fixes the words used for its domain so that code, docs and conversations mean the same thing.

## Language

### Tenancy and the demo

**Organization**:
The employer whose people, structure and records live in one Tenure installation's tenant boundary. Every record belongs to exactly one Organization.
_Avoid_: Tenant, workspace, account, org (in prose)

**Visitor**:
A person on the public site who has not signed in.
_Avoid_: Guest, anonymous user, lead

**Demo organization**:
A temporary **Organization** created for one **Visitor**, filled with generated data, and deleted automatically when its lifetime ends.
_Avoid_: Sandbox, trial, demo account, playground

**Provisioning**:
The creation and filling of a **Demo organization**, shown to the **Visitor** step by step while it happens.
_Avoid_: Seeding (that is the data step inside it), onboarding, setup

### Structure and access

**Company**:
One legal entity inside an **Organization**, with an optional parent company. Every **Employee** belongs to exactly one Company.
_Avoid_: Organization (for a legal entity), branch, business unit, tenant

**Department**:
A group of people shared by all the **Companies** of an **Organization**. A person belongs to at most one Department.
_Avoid_: Team (that is a manager's **direct reports**), division, business unit

**Account kind**:
The single access level of a person's account: **Employee** or **Admin**. There are no other roles and no per-feature permission list.
_Avoid_: Role, user type, permission level

**Employee**:
The **Account kind** of a person who uses the Me area, and the My team area when they are a **Manager**. Also the plain word for any person employed by the **Organization**.
_Avoid_: User (in prose), staff member, worker

**Admin**:
The **Account kind** that also uses the Organization area. An Admin is employed like everyone else and has their own Me area.
_Avoid_: SuperAdmin, HR role, owner, administrator role

**Manager / direct report**:
A person is a Manager if, and only if, at least one Invited or Active person names them as reporting manager; those people are their direct reports. Computed from the reporting line, never stored.
_Avoid_: Manager role, supervisor flag, team lead

**Compensation permission**:
The one extra grant an **Admin** can hold: seeing and changing other people's pay. The first Admin of an **Organization** holds it automatically.
_Avoid_: Salary access, payroll role

### Lifecycle

**Invited / Active / Ended**:
The three lifecycle states of a person. Invited: exists but has not chosen a password through their invitation link. Active: employed with an activated account. Ended: employment has ended; the record and its history are kept.
_Avoid_: Pending, enabled, disabled, deleted, deactivated, archived

**End employment**:
The lifecycle action that moves an Invited or Active person to Ended on a last working day, with a reason (Resigned, Terminated or Other).
_Avoid_: Delete, deactivate, remove, fire, offboard

**Suspend access**:
The action that blocks an Active person's sign-in and ends their sessions without ending employment. **Restore access** undoes it.
_Avoid_: Deactivate, disable, lock, ban

### Time and leave

**Shift**:
A person's working pattern: working days, start and end times, a **Shortfall allowance** and a colour. A person has exactly one Shift at a time.
_Avoid_: Schedule, roster, work pattern

**Shortfall allowance**:
Minutes of a **Shift** added to the hours worked before a day is labelled Present, Half day or Absent.
_Avoid_: Tolerance, grace period, buffer

**Holiday set**:
A named set of dated public holidays with one pay multiplier for work on those days.
_Avoid_: Holiday calendar, holiday list, public holiday group

**Leave year**:
The calendar year, the same for everyone, over which leave is granted, accrued, carried forward and reset.
_Avoid_: Fiscal year, leave period, cycle

**Leave policy**:
A kind of leave: name, colour, paid or unpaid, accrual and reset rule, carry-forward number, and the audience it applies to (evaluated live). Balances are kept per person and Leave policy.
_Avoid_: Leave plan, entitlement, leave category

**Attendance correction**:
A person's request to change the check-in and check-out times of a day, decided by their **Manager** or an **Admin**. An approved correction replaces the original check-ins.
_Avoid_: Regularization, adjustment, time fix

### Pay

**Pay structure**:
The salary components that apply to one person and their amounts, in the **Organization**'s currency.
_Avoid_: Payroll, salary package, compensation plan

**Payslip preview**:
A read-only view of the current month's payslip computed from a person's **Pay structure**: earnings, deductions and net. Nothing is stored, issued or paid.
_Avoid_: Payslip, payroll run, pay stub

### Hiring

**Candidate task**:
A checklist item on a candidate: name, start and end dates, an optional **Feedback provider**, a status and feedback.
_Avoid_: Interview, assignment, hiring step

**Feedback provider**:
Any **Employee** named on a **Candidate task** to set its status and feedback. They see only their own tasks, under Feedback requests in the Me area.
_Avoid_: Interviewer, reviewer, hiring manager

### Requests and records

**Waiting**:
The status of a request that awaits a decision, in every request module (`waiting` on the wire).
_Avoid_: Pending, open, submitted, in review

**Automatic approval**:
A step of a request that someone other than the requester must take, taken at once by the system when no person is an eligible decider for it.
_Avoid_: Self-approval, auto-accept, bypass

**Record comment**:
A comment an **Admin** leaves on a **Company** record or a person's profile, with mentions. Kept in its own table, never in the audit trail.
_Avoid_: Note, audit entry, remark
