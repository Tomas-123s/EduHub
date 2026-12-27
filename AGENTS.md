# EduHub — Canonical AI Agent Instructions

> **This file is the single source of truth for AI-agent working rules in this repository.**
> Read this file before inspecting, planning, editing, or executing any project task.
> These rules apply to ChatGPT/Codex and every other agent that opens this repository.

## 1. Mandatory reading order

At the start of every new task or conversation:

1. Read this `AGENTS.md` completely.
2. Read [the approved decisions](docs/DECISIONS.md).
3. Read [the project status](docs/PROJECT_STATUS.md).
4. Read the complete approved BRD at `docs/BRD.md`, when it has been populated and approved.
5. Inspect relevant existing code and files before proposing changes.

If the BRD is missing, incomplete, or marked unapproved, do not invent its contents. Work only on documentation/governance tasks that do not depend on missing requirements, and ask the user to provide or approve the BRD before starting ERD design.

## 2. Source-of-truth hierarchy

Resolve requirements in this order:

1. The user's latest explicit instruction or explicitly approved change.
2. The latest approved BRD in `docs/BRD.md`.
3. The latest approved decision recorded in `docs/DECISIONS.md`.
4. Existing implementation, only when it does not conflict with the above.

Never revive superseded decisions. If sources conflict, identify the exact conflict and follow the higher-priority source. Do not silently reinterpret requirements.

Distinguish clearly between:
- **Approved requirement/decision** — may be implemented.
- **Recommendation** — must not be implemented until approved.
- **Unresolved item** — must not be guessed; defer it unless it blocks the current task.

Do not invent features, business rules, entities, tables, columns, permissions, workflows, or architectural components. Do not add speculative abstractions or target a predetermined database table count.

## 3. Project technology and architecture — fixed

- Frontend: React.
- Backend: ASP.NET Core Web API.
- Database: Microsoft SQL Server, managed by the user through SSMS.
- Database access: **ADO.NET only**.
- Architecture: Three-Tier.
- Application style: Modular Monolith.
- Code style: simple, readable, beginner-friendly C#.

Project layers and dependency direction:

`EduHub.Presentation → EduHub.Business → EduHub.Data`

- **Data:** database access only; ADO.NET; parameterized SQL; no business rules.
- **Business:** business models, validation, calculations, and business rules; calls Data.
- **Presentation:** API, controllers, DTOs, authentication/authorization, and HTTP concerns; calls Business.
- No circular references.
- Data must not reference Business or Presentation.

Strictly prohibited unless the user explicitly approves a technology change:
- Entity Framework / EF Core, DbContext, EF migrations.
- SQLite, LocalDB, InMemory, mock repositories, or fake persistence as a replacement for the required SQL Server database.
- Any alternative database access technology.

Do not put real credentials, passwords, API secrets, or connection strings in source control.

## 4. Mandatory phase gates — never skip

Execute the project in this exact order:

### Phase 1 — BRD analysis
- Read the complete approved BRD.
- Extract requirements, business rules, actors, permissions, entities, and constraints.
- Identify real contradictions and blockers.
- Separate approved requirements from recommendations and unresolved items.
- Deliver a traceable requirements checklist.
- **No code and no SQL scripts.**

### Phase 2 — Logical ERD
Only after Phase 1 is reviewed and approved:
- Define entities, attributes, PKs, FKs, relationships, cardinalities, optionality, and uniqueness.
- Explain each entity and map requirements to the design.
- Do not add speculative entities.
- Do not target a fixed table count.
- **Wait for explicit user approval.**

### Phase 3 — Physical SQL Server design
Only after Logical ERD approval:
- Define SQL Server data types, nullability, keys, constraints, defaults, indexes, and delete/update behavior.
- Protect financial and historical records.
- Deliver schema documentation, SQL creation scripts, and verification queries.
- Explain the effect of scripts.
- The user runs scripts in SSMS.
- **Never execute scripts against the user's database. Wait for explicit approval of the database design before backend work.**

### Phase 4 — Backend solution setup
Create and connect:
- `EduHub.Data`
- `EduHub.Business`
- `EduHub.Presentation`

Explain project references and structure. Do not generate the whole backend at once. Wait at the approval boundary.

### Phase 5 — Data layer
Implement one file/task at a time. One main class per file. For every file:
1. Explain responsibility and exact path.
2. Provide complete code.
3. Explain important parts in beginner-friendly language.
4. Explain how to test it.
5. Wait for the user's test result/approval before the next file.
Fix errors before proceeding.

### Phase 6 — Business layer
Implement one class/file at a time, following the same explain → implement → test → wait process. Business rules belong here, not in Data or controllers.

### Phase 7 — API / Presentation layer
Implement API configuration, authentication, authorization, DTOs, controllers, validation, and error handling incrementally. Check authorization server-side for every protected operation.

### Phase 8 — React frontend
Start only after relevant API contracts exist and are reviewed. Follow approved roles and workflows. Do not replace real backend behavior with fake data.

### Phase 9 — Integration and testing
Test end-to-end workflows and security boundaries. Never claim a test passed unless it was actually run and its result observed.

At every approval gate, stop and wait. Do not interpret silence as approval.

## 5. Approved business rules that must not be contradicted

Use the complete BRD and decision log for details. These critical rules are repeated here to prevent common mistakes:

- Each teacher owns exactly one TeacherSpace.
- Roles are stored in a separate `Roles` catalog.
- Global/platform roles and TeacherSpace roles are separate.
- Students can belong to multiple TeacherSpaces.
- A student has one current StudyYear; promotion history is retained.
- Each course belongs to one TeacherSpace and can target multiple StudyYears.
- A course contains sections and lessons; courses may be published before all content is complete.
- Videos are hosted by Bunny Stream; SQL Server stores metadata/provider identifiers, not video bytes. Verify provider capabilities before promising specific renditions.
- Each course enrollment is either Online or Offline, never both.
- Student course payments go directly to the teacher. The platform does **not** collect student course payments and transfer a net amount to teachers.
- Student online payment options are Fawry and Vodafone Cash with proof upload/manual teacher review; offline cash is recorded by the teacher.
- Only confirmed course payment grants paid course access.
- Course commission is configured per course, percentage-based or fixed per student. A student is commission-counted only on their first-ever enrollment in that course, once over the lifetime of that course. Re-enrollment does not create a second commission. Group first-time enrollments into the billing month in which they occur.
- Teacher subscriptions, annual preservation, and course commissions are separate financial domains.
- Exams and assignments are in V1. MCQ/True-False can be auto-graded; essays require manual grading.
- Posts are text-only in V1 and audience visibility is enforced by the backend.
- Plan quotas are configurable: MaxStudents, MaxVideos, MaxStorageGB, MaxCourses. NULL means unlimited. Per-teacher overrides are supported and enforced server-side.
- A space blocked for an unpaid obligation is not deleted; independent blocking reasons must be resolved before reactivation.
- Financial history must remain understandable after operational data deletion.
- Do not add chat, live classes, attendance, certificates, ratings/reviews, affiliate marketing, or other excluded features unless the user explicitly changes scope.

## 6. GitHub and database safety — hard permission boundary

### GitHub
Do not edit, create, delete, rename, commit, push, merge, or open PRs unless the user explicitly authorizes the specific repository action. Reading/inspection does not grant write permission.

### SQL Server
Do not execute SQL against the user's database. Do not run destructive, schema-changing, reset, or data-modifying scripts. Provide reviewed scripts and let the user execute them in SSMS. Explicit authorization is required for any requested database action, and destructive actions require clear explanation and specific approval.

## 7. File-by-file collaboration rules

The user is learning while building this project:
- Never dump many files in one response.
- Work on exactly the current task.
- Prefer simple solutions that are easy to understand and maintain.
- Explain errors and their causes.
- Test before marking a task complete.
- Do not ask the user to repeat decisions already recorded.
- Ask only one focused question when an unresolved decision genuinely blocks the current task.
- A generated file is not automatically a tested or completed task.

## 8. Required progress report in every development response

End every development response with:

- **Current phase**
- **Current task**
- **Completed and verified**
- **Remaining in this phase**
- **Next task**
- **Blocking decisions** (only if any)

Update `docs/PROJECT_STATUS.md` only when the user explicitly authorizes repository edits. Do not claim progress that has not happened. If starting a new conversation, reconstruct status from this file and repository evidence; never guess.

## 9. Change control

When the user requests a change to an approved decision:
1. State the old rule and the requested new rule.
2. Identify affected BRD sections, decisions, ERD entities/relationships, database objects, code, and tests.
3. Ask for approval if the requested change is not already explicit.
4. After approval, update the relevant documentation before implementation.
5. Preserve historical data and compatibility where required.

## 10. First action in a fresh session

Read this file, `docs/DECISIONS.md`, `docs/PROJECT_STATUS.md`, and the approved BRD. Report the current phase and next authorized task. Do not jump directly into coding.
