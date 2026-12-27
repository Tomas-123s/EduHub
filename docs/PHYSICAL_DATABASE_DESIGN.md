# EduHub — Physical SQL Server Database Design

**Status:** Created on the local SQL Server after the user's request. Review/approval is still required before backend implementation.

## Database and conventions

- Database name: `EduHub`.
- SQL Server schema: `dbo`.
- Primary keys: `BIGINT IDENTITY(1,1)` for generated business records; fixed small integer keys for the twelve `StudyYears` rows.
- Text: `NVARCHAR`; user-entered text is Unicode.
- Timestamps: `DATETIME2(0)` stored in UTC. Defaults use `SYSUTCDATETIME()`.
- Money: `DECIMAL(12,2)` in EGP. Percentages: `DECIMAL(5,2)` from 0 through 100.
- Flags: `BIT`; statuses and modes use `NVARCHAR` with `CHECK` constraints.
- Receipt/question image content: `VARBINARY(MAX)` with image metadata. Receipt images are nullable to support post-retention deletion while retaining review rows.
- No cascade delete is used for financial history. Foreign keys from retained financial rows to operational rows use `SET NULL` only where cleanup must be allowed; snapshot columns preserve identity and values.
- Tables are created once in an empty `EduHub` database. The script does not drop or reset existing objects.

## Table inventory

### Identity and authorization

`People`, `UserAccounts`, `TeacherProfiles`, `StudentProfiles`, `AssistantProfiles`, `Roles`, `Permissions`, `UserRoles`, `RolePermissions`, `TeacherSpaces`, `SpaceMembers`, `SpaceMemberPermissions`.

### Academic records

`StudyYears`, `AcademicYears`, `StudentStudyYearHistory`.

### Plans and subscriptions

`TeacherPlans`, `TeacherSubscriptions`, `TeacherQuotaOverrides`, `TeacherSubscriptionPayments`, `TeacherSubscriptionPaymentReceipts`.

### Courses and student payments

`Courses`, `CourseStudyYears`, `CourseSections`, `Lessons`, `Videos`, `Discounts`, `DiscountCourses`, `CourseEnrollments`, `CoursePayments`, `CoursePaymentReceipts`.

### Platform commissions

`CourseCommissionSettings`, `MonthlyCommissionStatements`, `CommissionDueDateChanges`, `MonthlyCourseDues`, `CourseCommissionStudents`, `MonthlyCommissionSettlements`, `MonthlyCommissionSettlementReceipts`.

`CourseCommissionStudents` has one unique lifetime row per course/student. It records the first enrollment and that student's price and commission-setting snapshots. A monthly course due aggregates those rows for the first-enrollment month. Re-enrollment cannot create a second row.

### Assessments and posts

`Assessments`, `AssessmentQuestions`, `AssessmentQuestionOptions`, `AssessmentQuestionImages`, `AssessmentAttempts`, `StudentAnswers`, `TeacherPosts`.

### Preservation and space operations

`SpacePreservationRecords`, `PreservationReceiptSubmissions`, `SpaceBlockingReasons`, `TeacherSpaceStatusHistory`.

## Integrity rules implemented in SQL

- Unique normalized login phone and unique normalized email when present.
- One TeacherSpace per owner.
- One active membership per person/space and one active course enrollment per member/course, using filtered unique indexes. Historical ended/cancelled rows remain.
- Exactly twelve seeded study years, with the approved progression and no thirteenth year.
- One promotion-history row per student/academic year, linked to a qualifying preservation record from the same academic year.
- Academic years hold configurable preservation price, grace period, and preservation active status; each space/year record snapshots price and grace period.
- One active teacher subscription per space.
- One current commission setting per course; commission type/value and date ranges checked.
- One lifetime commission-count row per course/student and unique first enrollment.
- One statement per TeacherSpace/billing month, one course due per statement/course, and one settlement per statement.
- Commission due-date extensions, exceptions, and waivers have an audit row with actor and timestamp.
- At most one pending receipt per payment/preservation/settlement obligation. Every proof attempt is a separate row.
- One applied discount per course payment; nonnegative final amount; discount type/value checks.
- One correct MCQ option per question (the requirement that an MCQ has at least one correct option and that options are used only for MCQ remains a Business-layer validation).
- One assessment attempt per enrollment/assessment in V1; one answer per question per attempt.
- Independent block reasons with a reason-specific related obligation.
- Filtered unique indexes prevent duplicate active blocking reasons for the same commission statement, subscription, or preservation record.

## Rules enforced by the application

Some rules span rows or depend on workflow and are not expressed as simple SQL constraints:

- `LoginPhone` and `NormalizedEmail` must be normalized before insert/update.
- A profile type must match `UserAccounts.AccountType`; an owner must be a teacher; a member must be a student or assistant; and role/permission scopes must match.
- A member's course enrollment must reference a membership in the same TeacherSpace as the course.
- Assessment question/answer field shape must match question type; marking and final grading status depend on all answers.
- A correct-answer reveal requires a closed assessment and completed grading.
- Discount/course/TeacherSpace ownership must match; at most one discount is applied and the calculated amount cannot be negative.
- Payment, enrollment, subscription, preservation, commission, and blocking state transitions are server-side workflows.
- Global student promotion after preservation is performed once per student/academic year if at least one relevant space was preserved.
- Image compression, image validation, scheduled seven-day deletion, and retryable cleanup are application/background-job responsibilities.
- Bunny processing/playback/deletion status follows the provider workflow; no video bytes are stored in SQL Server.

## Delete behavior

- No `ON DELETE CASCADE` is used.
- Courses use `IsDeleted` and `DeletedAt`; course history remains.
- User/person data is not automatically anonymized or deleted.
- Financial obligations, proof attempts, review metadata, snapshots, monthly dues, and status history are retained.
- For staged TeacherSpace cleanup, nullable operational foreign keys on financial rows can be set null; snapshot identifiers/names/prices remain. The script uses explicit `ON DELETE SET NULL` only on those nullable references.
- All other foreign keys use the default `NO ACTION`, preventing accidental deletion of referenced history.

## Index approach

The SQL script adds indexes for login lookup, user/account status, space membership, course and lesson ordering, enrollment lookup/date, pending receipts, assessment attempts and essay grading, commission periods, subscription expiry, preservation status, and unresolved block reasons. It avoids indexing every column.

## Execution boundary

`Database/Scripts/01_CreateEduHub.sql` created the new `EduHub` database on the local SQL Server after the user said the old database had been deleted and asked to create the new one. The script is a one-time initial-creation script; do not rerun it against the existing database. A read-only metadata check confirmed 48 application tables, 88 foreign keys, 102 check constraints, 126 indexes, and exactly twelve seeded StudyYears. The only data inserted by the script is the twelve StudyYears. Review and approve this physical design before backend implementation.
