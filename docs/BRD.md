# EduHub – Complete Business Requirements Document (BRD)
**Project:** EduHub – Multi-Teacher Educational Platform  
**Version:** 1.0  
**Date:** December 27, 2026  
**Document Status:** Primary Requirements Reference  
**Target:** AI-Assisted Software Development

---

# 1. Project Overview

## 1.1 Project Description

EduHub is a multi-teacher educational platform designed primarily for the Egyptian school education system.

The platform allows multiple independent teachers to create and manage their own educational spaces, publish courses, organize lessons, manage students, receive payments, create exams and assignments, and monitor their educational activities.

Each teacher owns exactly one dedicated educational space called `TeacherSpace`.

Students can join multiple TeacherSpaces and enroll in multiple courses across different teachers.

The platform owner (PlatformAdmin) manages the entire system, including teacher accounts, subscriptions, plans, commissions, financial records, academic years, and platform operations.

EduHub is a shared platform with a common frontend and backend, not separate applications for each teacher.

## 1.2 Target Users

- Platform Administrators.
- Teachers.
- Students.
- Teaching Assistants.

## 1.3 Main Objectives

1. Provide a centralized educational platform for multiple independent teachers.
2. Allow teachers to manage their students and courses independently.
3. Organize courses into sections and lessons.
4. Support online and offline student enrollment.
5. Manage course payments and receipt verification.
6. Generate platform commission dues based on student enrollments.
7. Support exams and homework with automatic and manual grading.
8. Manage teacher subscriptions and configurable usage limits.
9. Preserve academic and financial history.
10. Provide a secure and scalable system that can support thousands of users.

---

# 2. Project Scope

## 2.1 Included in Version 1

- User accounts and authentication.
- Platform administration.
- Teacher profiles and TeacherSpaces.
- Student profiles.
- Assistant accounts and permissions.
- Roles and permissions.
- Egyptian school grades.
- Academic years.
- Student grade promotion and history.
- Courses.
- Course sections.
- Lessons.
- Video management through Bunny Stream.
- Online and offline enrollments.
- Course payments.
- Payment receipts and manual verification.
- Course discounts.
- Exams.
- Assignments/homework.
- Multiple-choice questions.
- True/False questions.
- Essay questions.
- Automatic grading.
- Manual grading.
- Question images with compression.
- Student assessment attempts and answers.
- Teacher posts.
- Teacher subscription plans.
- Teacher subscriptions.
- Usage quotas and individual overrides.
- Platform commission management.
- Monthly teacher commission dues.
- Teacher commission payments and receipts.
- Annual TeacherSpace data preservation.
- Space suspension and reactivation.
- Background processing for image expiration and cleanup.
- Admin dashboards.
- Teacher dashboards.
- Student dashboards.
- Assistant dashboards.

## 2.2 Excluded from Version 1

Do not implement these features unless explicitly requested later:

- Live classes or video conferencing.
- Internal chat or messaging.
- Attendance tracking.
- Certificates.
- Public ratings and reviews.
- Affiliate marketing.
- Public marketplace for unrelated courses.
- Advanced learning analytics not required by the core workflows.
- Unnecessary integrations or speculative features.

Exams and assignments are INCLUDED in V1 and must not be excluded based on earlier scope discussions.

---

# 3. Technology Stack and Architecture

## 3.1 Required Technology

| Component | Technology |
|---|---|
| Frontend | React |
| Backend | ASP.NET Core Web API |
| Programming Language | C# |
| Database | Microsoft SQL Server |
| Database Management | SQL Server Management Studio (SSMS) |
| Data Access | ADO.NET |
| Video Hosting | Bunny Stream |
| Architecture | Three-Tier Architecture |
| Application Structure | Modular Monolith |

## 3.2 Strict Database and Data Access Requirements

- SQL Server is the only database.
- Use ADO.NET for all database operations.
- Do not use Entity Framework Core.
- Do not use DbContext.
- Do not use EF migrations.
- Do not use SQLite.
- Do not use LocalDB as a replacement for the intended SQL Server database.
- Do not use InMemory databases or mocked persistence.
- SQL scripts must be compatible with SQL Server and executable through SSMS.

The actual database must be created in SQL Server.

## 3.3 Three-Tier Architecture

The backend must consist of three separate projects/layers.

### A. Data Layer

Responsibilities:

- Database connections.
- SQL commands.
- SELECT, INSERT, UPDATE, and DELETE operations.
- Stored procedure execution when needed.
- Mapping database results to application models.
- Database transactions.

Rules:

- ADO.NET only.
- No business rules.
- No API controllers.
- No HTTP handling.
- No direct interaction with React.
- No Entity Framework.

### B. Business Layer

Responsibilities:

- Business entities/models.
- Business rules.
- Validation.
- Calculations.
- Authorization-related business checks.
- Workflow management.
- Calling Data Layer methods.
- Coordinating multiple database operations.

All important business rules must be enforced here or in the appropriate secure backend service, never only in the frontend.

### C. Presentation Layer (API)

Responsibilities:

- ASP.NET Core Web API.
- Controllers and endpoints.
- Request and response DTOs.
- Authentication and authorization integration.
- HTTP status codes.
- Calling Business Layer services.
- Returning structured API responses.

The API must not contain database SQL queries or duplicate business logic.

### 3.4 Project References

Required dependency direction:

- Presentation Layer references Business Layer.
- Business Layer references Data Layer.
- Data Layer must not reference Business or Presentation.
- No circular project references.

### 3.5 Code Style

The developer is a beginner/intermediate C# student.

Therefore:

- Write simple and readable C#.
- Prefer clear methods and classes.
- Avoid unnecessary abstractions.
- Avoid overengineering.
- Avoid unnecessarily advanced language features.
- Use understandable naming conventions.
- Keep classes focused on one responsibility.
- Add useful comments when the code is not self-explanatory.
- Do not generate huge, complicated classes.

### 3.6 Authentication and Security

Use established ASP.NET Core security mechanisms.

- Use secure password hashing through supported ASP.NET Core Identity security APIs.
- Do not implement password hashing manually.
- Do not store plaintext passwords.
- Use JWT Bearer authentication for API access.
- Validate tokens on protected endpoints.
- Enforce account status and authorization server-side.
- Never expose secrets, database credentials, JWT signing keys, or Bunny API secrets in the frontend.
- Apply appropriate login attempt limits and account protection.
- Use secure configuration and environment variables.

Do not introduce EF Core merely to use Identity. If the Identity persistence integration requires custom ADO.NET implementation, keep it compatible with the required architecture.

---

# 4. Accounts and User Management

## 4.1 People and User Accounts

Every person using EduHub has:

- One record in `People`.
- One corresponding record in `UserAccounts`.

These records have a one-to-one relationship.

`People` stores common personal information.

`UserAccounts` stores authentication and account information.

## 4.2 Account Types

Every account has exactly one primary AccountType:

- Teacher
- Student
- Assistant

`PlatformAdmin` is NOT an AccountType. It is a global platform role.

## 4.3 Profiles

Use separate profile entities for:

- TeacherProfiles.
- StudentProfiles.
- AssistantProfiles.

An Assistant is a distinct account type, not a Student or Teacher temporarily assigned an Assistant role.

## 4.4 Roles

Use one dedicated table named:

`Roles`

Roles must support distinguishing their scope:

- Global roles.
- TeacherSpace roles.

Use:

`UserRoles`

For assigning global platform roles.

Use:

`SpaceMembers.RoleId`

For assigning a member's role inside a TeacherSpace.

Do not mix global platform permissions with TeacherSpace membership permissions.

## 4.5 Platform Administrator

PlatformAdmin has full platform administration permissions.

The administrator can:

- Manage users.
- Manage teachers.
- Manage TeacherSpaces.
- Manage plans and subscriptions.
- Manage commission settings.
- Review financial receipts.
- Manage academic years.
- Manage preservation records.
- Suspend and reactivate spaces.
- Configure system-wide settings.

---

# 5. TeacherSpaces and Membership

## 5.1 TeacherSpace Ownership

Every teacher owns exactly ONE TeacherSpace.

A TeacherSpace is created and owned by one teacher.

The owner is represented by:

`TeacherSpaces.OwnerPersonId`

The owner is not required to be inserted as an ordinary SpaceMember.

## 5.2 SpaceMembers

A TeacherSpace contains members, including:

- Students.
- Assistants.

Students can join multiple TeacherSpaces.

An assistant may be assigned to a teacher's space through a separate account.

## 5.3 Assistant Management

Teachers can add assistants.

Each assistant has a separate account.

The teacher controls the assistant's permissions individually.

There are no mandatory default assistant permissions.

Use:

`SpaceMemberPermissions`

To store individual permissions.

Support both granting and denying permissions.

The teacher must not be able to grant an assistant platform-level administrative permissions.

---

# 6. Egyptian Academic System

## 6.1 Study Years

The platform supports exactly 12 school grades:

### Primary

1. Primary 1
2. Primary 2
3. Primary 3
4. Primary 4
5. Primary 5
6. Primary 6

### Preparatory

7. Preparatory 1
8. Preparatory 2
9. Preparatory 3

### Secondary

10. Secondary 1
11. Secondary 2
12. Secondary 3

Do not create a 13th grade.

## 6.2 Academic Years

Academic years must be stored independently.

PlatformAdmin can configure:

- Academic year name.
- Start date.
- End date.
- Preservation grace period.
- Active status.

The exact academic calendar dates must be configurable, not hardcoded.

## 6.3 Student Current Grade

Every student has one current StudyYear.

A course may target multiple StudyYears.

Students should see courses matching their current grade, subject to their TeacherSpace membership and other access rules.

## 6.4 Student Promotion

Promotion mapping:

| Current Grade | Next Grade |
|---|---|
| Primary 1 | Primary 2 |
| Primary 2 | Primary 3 |
| Primary 3 | Primary 4 |
| Primary 4 | Primary 5 |
| Primary 5 | Primary 6 |
| Primary 6 | Preparatory 1 |
| Preparatory 1 | Preparatory 2 |
| Preparatory 2 | Preparatory 3 |
| Preparatory 3 | Secondary 1 |
| Secondary 1 | Secondary 2 |
| Secondary 2 | Secondary 3 |
| Secondary 3 | Graduated |

Promotion must happen only once per student per academic year.

## 6.5 Promotion History

Use:

`StudentStudyYearHistory`

To preserve the student's grade history.

Never overwrite historical grade transitions.

## 6.6 Preservation and Global Promotion Rule

A student may belong to several TeacherSpaces.

Each TeacherSpace independently decides whether to pay its annual data preservation fee.

The student's global academic promotion follows this rule:

- If at least one TeacherSpace containing the student has preserved its data for that academic year, the student is promoted globally.
- If none of the student's relevant TeacherSpaces preserved data, the student is not promoted.
- A non-preserved TeacherSpace may be deleted even if another TeacherSpace preserved its data.
- The student's global promotion must not be duplicated because the student belongs to multiple spaces.

---

# 7. Courses and Educational Content

## 7.1 Courses

Every course belongs to exactly one TeacherSpace.

A course contains:

- Title.
- Description.
- Original price.
- Target StudyYears.
- Publication status.
- Creation and update timestamps.

A course can target multiple StudyYears.

## 7.2 Course Publishing

Teachers can:

- Create courses.
- Edit courses.
- Publish courses before completion.
- Add new lessons after publication.
- Release content incrementally, such as weekly.
- Modify existing course content.
- Delete courses.

A published course is not required to be complete.

## 7.3 Course Deletion

Course deletion must be soft deletion.

Historical records must remain available, including:

- Enrollments.
- Payments.
- Receipts and verification history.
- Commission records.
- Assessment history.

Do not permanently delete financial records because a course is deleted.

## 7.4 Course Sections

Every course can contain multiple sections.

Use:

`CourseSections`

Example:

Course: Mathematics

- Section 1: Algebra
  - Lesson 1
  - Lesson 2
- Section 2: Geometry
  - Lesson 1
  - Lesson 2

Each section belongs to one course.

Each section must support:

- Title.
- Description.
- SortOrder.

## 7.5 Lessons

Each section contains multiple lessons.

Each lesson must support:

- Title.
- Description.
- SortOrder.
- Publication status.
- Optional availability date/time.

Teachers can add lessons after the course is published.

---

# 8. Video Management

## 8.1 Video Provider

Use Bunny Stream for video hosting and processing.

SQL Server stores video metadata and provider identifiers, not the video file bytes.

## 8.2 Upload Workflow

1. Teacher requests permission to upload a video.
2. Backend verifies the teacher's permissions and subscription limits.
3. Backend securely generates the required Bunny upload authorization.
4. Frontend uploads directly to Bunny Stream.
5. Backend stores the video metadata and Bunny provider ID.
6. The system tracks processing status.
7. Video becomes playable only after processing is complete.

Never expose Bunny API secrets to React.

## 8.3 Video Processing

Support processing states such as:

- Pending.
- Processing.
- Ready.
- Failed.
- DeletePending.
- Deleted.

A video must not be playable before it is ready.

## 8.4 Playback Authorization

Before allowing playback, verify:

- TeacherSpace status.
- Student membership.
- Course enrollment.
- Payment confirmation where applicable.
- Course and lesson publication status.
- Video processing status.

## 8.5 Video Deletion

Video deletion must be reliable.

- Mark videos for deletion.
- Request deletion from Bunny.
- Confirm provider deletion.
- Mark the video as deleted only after confirmation.
- Retry failed deletion operations.

## 8.6 Video Quality and Storage

The platform should support the selectable quality options provided by the video provider.

The user wants compressed video and selectable playback quality.

Do not invent exact encoding settings or assume that a particular rendition is available before checking Bunny Stream's actual capabilities.

---

# 9. Student Enrollment

## 9.1 Enrollment Rules

A student enrolls in a course through their membership in the course's TeacherSpace.

Use:

`CourseEnrollments`

Each enrollment has exactly one mode:

- Online.
- Offline.

A student cannot be both Online and Offline in the same course enrollment.

However:

- A student may enroll Online in one course.
- The same student may enroll Offline in another course.
- A student may have both Online and Offline enrollments in the same TeacherSpace across different courses.

Enrollment mode belongs to the enrollment record, not to the global student account.

## 9.2 Enrollment Uniqueness

Prevent duplicate active enrollments for the same student and course.

The logical relationship is:

`CourseId + SpaceMemberId`

## 9.3 Enrollment Status

Support appropriate enrollment states, including:

- Pending.
- Active.
- Cancelled.
- Completed.

The backend must control transitions.

---

# 10. Course Payments

## 10.1 Payment Ownership

IMPORTANT:

Students pay the teacher directly.

EduHub does NOT receive the student's course payment as an intermediary.

The platform records payment and verification information but does not collect the course price from the student.

## 10.2 Payment Methods

The agreed payment options are:

### Online Students

- Fawry.
- Vodafone Cash.

### Offline Students

- Cash paid directly to the teacher.

The payment workflow and proof submission must be supported inside EduHub.

Do not redirect the student to WhatsApp for receipt submission.

The exact external payment provider integration is not selected.

## 10.3 Payment Workflow

1. Student enrolls in a course.
2. Student sees the course payment amount.
3. Student pays the teacher directly using the applicable payment method.
4. Student uploads payment proof inside EduHub where required.
5. The receipt is stored and marked Pending.
6. Teacher reviews the payment.
7. Teacher accepts or rejects the payment.
8. If accepted, the payment becomes Confirmed.
9. The enrollment becomes active and course access is granted.
10. If rejected, the student may submit another receipt attempt.

Offline cash payments may be recorded and confirmed by the teacher through the platform.

## 10.4 Payment Rules

- One full payment per course enrollment.
- No installments or partial payments in V1.
- Uploading a receipt does not activate the course.
- Only confirmed payment activates course access.
- A rejected receipt must not overwrite a previous receipt.
- Each submission attempt is a separate record.
- Payment history must remain available.

## 10.5 Payment Records

Preserve:

- Original price.
- Discount amount.
- Final amount.
- Payment status.
- Payment method.
- Submission time.
- Review time.
- Reviewing teacher.
- Review notes.

---

# 11. Receipt Image Management

## 11.1 Storage

Compressed receipt images are stored in SQL Server using:

`VARBINARY(MAX)`

Images must be compressed before being saved.

The application must validate image content and size.

## 11.2 Receipt Retention

For student course-payment receipts:

- Pending receipts must remain stored until the teacher reviews them.
- The 7-day retention period starts only after the teacher accepts or rejects the receipt.
- Delete the image 7 days after that decision.
- Keep payment and verification metadata after image deletion.
- Keep the receipt record and historical review information.

Deleting the image must not delete the financial record.

Use a reliable background process for scheduled image cleanup.

Do not rely on the user opening the dashboard to trigger deletion.

---

# 12. Discounts

## 12.1 Discount Types

Support:

- Fixed amount discount.
- Percentage discount.

## 12.2 Discount Scope

A discount belongs to a TeacherSpace.

Teachers can select which courses are eligible.

Use a many-to-many relationship between Discounts and Courses.

## 12.3 Discount Rules

- No discount stacking in V1.
- A payment can have at most one applied discount.
- Discounts must be validated server-side.
- Discounts can have activation and expiration dates.
- Discount amount must never make the final course price negative.

## 12.4 Financial Snapshots

At payment creation, preserve:

- Original price.
- Discount type and value where applicable.
- Discount amount.
- Final amount.

Later discount changes must not modify historical payments.

---

# 13. Exams and Assignments

Exams and assignments are both supported in V1.

Use a shared assessment system rather than creating completely separate question systems.

An assessment has an AssessmentType:

- Exam.
- Assignment.

Both use the same question, answer, attempt, and grading infrastructure.

## 13.1 Teacher Capabilities

Teachers can:

- Create exams.
- Create assignments.
- Add questions.
- Edit questions.
- Arrange question order.
- Assign marks to questions.
- Add images to questions.
- Publish assessments.
- Review student answers.
- Grade essay answers manually.

Assessments are associated with a course.

Students eligible for that course can access its published assessments.

## 13.2 Supported Question Types

### A. Multiple Choice

Question type:

`MultipleChoice`

- Teacher writes a question.
- Teacher adds answer options.
- Correct answer is stored.
- Student selects an answer.
- System grades the answer automatically.

### B. True / False

Question type:

`TrueFalse`

- Teacher writes a statement/question.
- Teacher defines the correct Boolean answer.
- Student answers True or False.
- System grades automatically.

### C. Essay

Question type:

`Essay`

- Teacher writes the question.
- Student writes a text answer.
- The answer is submitted for teacher review.
- Teacher assigns marks.
- Teacher may add feedback.
- The answer remains pending until manually graded.

## 13.3 Question Images

Teachers can upload one or more images to a question.

Requirements:

1. Validate uploaded image content.
2. Compress the image before saving.
3. Store the compressed image.
4. Preserve image metadata.
5. Allow the question to reference its images.

Do not save unnecessarily large original images.

## 13.4 Assessment Attempts

Students submit assessment attempts.

The system must store:

- Student.
- Assessment.
- Attempt number.
- Start time.
- Submission time.
- Attempt status.
- Total marks.
- Earned marks.
- Grading completion status.

## 13.5 Student Answers

Store each student's answer separately.

Support:

- Selected option.
- Boolean answer.
- Essay text.
- Earned marks.
- Correctness where applicable.
- Grading status.
- Teacher feedback.
- Grading timestamp.
- Grader identity.

## 13.6 Grading Rules

- Multiple Choice: automatic grading.
- True/False: automatic grading.
- Essay: manual teacher grading.

If an assessment includes both automatically graded and essay questions, the attempt must remain partially graded until the teacher finishes grading the essay answers.

The final score must account for all question marks.

## 13.7 Assessment Details Not Yet Specified

Do not invent the following requirements:

- Maximum number of attempts.
- Time limits.
- Question randomization.
- Single-answer versus multiple-answer MCQ behavior.
- Whether students can edit answers after submission.
- Whether students can upload files or images as answers.
- Whether assessments require strict start/end availability windows.
- Whether automatic grading should reveal correct answers immediately.

Keep these configurable or defer them until explicitly decided.

---

# 14. Teacher Posts

Teachers can create text-only posts inside their TeacherSpace.

Posts do not support file attachments in V1.

Each post has an audience setting:

- OnlineOnly.
- OfflineOnly.
- Both.

## 14.1 Audience Rules

### OnlineOnly

Visible to student members who have at least one Online enrollment in a course in that TeacherSpace.

### OfflineOnly

Visible to student members who have at least one Offline enrollment in a course in that TeacherSpace.

### Both

Visible to all student members of that TeacherSpace.

Audience filtering must be enforced by the backend.

---

# 15. Teacher Plans and Subscriptions

## 15.1 Teacher Plans

PlatformAdmin manages teacher subscription plans.

Each plan includes:

- Name.
- Price.
- Duration.
- Active status.
- Maximum students.
- Maximum videos.
- Maximum storage in GB.
- Maximum courses.

## 15.2 Configurable Limits

The following limits must be configurable:

| Limit | Meaning |
|---|---|
| MaxStudents | Maximum active student memberships |
| MaxVideos | Maximum active videos |
| MaxStorageGB | Maximum video storage |
| MaxCourses | Maximum non-deleted courses |

A NULL limit means Unlimited.

Do not hardcode numerical quota values.

## 15.3 Individual Teacher Overrides

PlatformAdmin can override limits for one teacher without modifying the shared plan.

Use explicit override modes:

- Inherit: use the plan limit.
- Limit: use the specified numerical value.
- Unlimited: no limit.

Do not confuse Inherit with Unlimited.

## 15.4 Usage Dashboard

Teacher dashboard displays:

- Current student usage versus limit.
- Current video usage versus limit.
- Current storage usage versus limit.
- Current course usage versus limit.

## 15.5 Quota Enforcement

The backend must enforce limits.

The frontend must not be the only enforcement mechanism.

When a plan limit is reduced below current usage:

- Do not delete existing data.
- Do not automatically deactivate existing courses or videos.
- Prevent new additions that exceed the new limit.
- Prevent new video uploads when the video/storage quota is exceeded.

## 15.6 Usage Definitions

- Students: active student memberships in the TeacherSpace.
- Courses: non-deleted courses.
- Videos: active videos.
- Storage: provider-reported Bunny Stream storage.

Before implementing storage calculations, verify what Bunny's reported storage metric includes.

Do not double-count source and encoded renditions.

## 15.7 Subscription Payments

Teacher subscriptions are separate from:

- Student course payments.
- Monthly platform commissions.
- Annual data preservation fees.

Teacher subscription proof images:

- Compressed before saving.
- Stored in SQL Server VARBINARY(MAX).
- Manually reviewed by PlatformAdmin.

Preserve subscription payment history.

The exact subscription payment provider and payment workflow details must not be assumed beyond the agreed manual review process and available payment options.

---

# 16. Platform Commission System

This is a critical financial requirement.

## 16.1 Payment Flow

Students pay teachers directly.

The platform calculates what each teacher owes EduHub.

Teachers transfer the commission amount to the platform at the end of each month.

EduHub must track the amount due and its settlement.

## 16.2 Commission Configuration

PlatformAdmin configures the commission for each course.

Two calculation modes are supported.

### Mode A: Percentage

The commission is a percentage of the course's original price.

Formula:

`CommissionPerStudent = OriginalCoursePrice × CommissionPercentage / 100`

Monthly amount:

`MonthlyDue = StudentCount × CommissionPerStudent`

### Mode B: Fixed Amount Per Student

PlatformAdmin sets a fixed monetary amount for each student.

Formula:

`MonthlyDue = StudentCount × FixedAmountPerStudent`

## 16.3 Commission Examples

Example A:

- Original course price: 200 EGP.
- Commission: 10%.
- Counted students: 100.
- Commission per student: 20 EGP.
- Monthly amount due: 2,000 EGP.

Example B:

- Fixed commission: 20 EGP per student.
- Counted students: 100.
- Monthly amount due: 2,000 EGP.

These are examples only, not fixed system defaults.

## 16.4 Commission Configuration Rules

PlatformAdmin can select:

- Percentage.
- Fixed amount per student.

PlatformAdmin can change the value whenever needed.

Historical dues must never be recalculated using newly configured values.

Each monthly calculation must preserve:

- TeacherSpace.
- Course.
- Billing year and month.
- Counted student count.
- Commission type.
- Commission value.
- Original course price used.
- Per-student calculation result where applicable.
- Total amount due.
- Calculation timestamp.

## 16.5 Monthly Student Counting Rule

This rule has been explicitly agreed.

Count every student who enrolled in a course during the billing month.

Examples:

| Enrollment Date | Counted in That Month? |
|---|---|
| Day 1 | Yes |
| Day 15 | Yes |
| Day 28 | Yes |
| Day 30 | Yes |
| Joined in the previous month only | No |

Rules:

- Count each student once per course per billing month.
- A student who joins near the end of the month is counted.
- Do not require the student to remain enrolled until the final day.
- Do not count the same student twice in the same course/month.
- A student who joined in a previous month only is not counted again merely because the enrollment continues.

The enrollment history must be sufficient to reconstruct the monthly calculation.

## 16.6 Monthly Billing

At the end of every month:

1. Determine the relevant enrollments for each course.
2. Calculate the unique counted students.
3. Load the applicable commission setting.
4. Calculate the amount owed.
5. Save a permanent monthly snapshot.
6. Display the amount in the teacher dashboard.
7. Aggregate the teacher's course dues into a monthly statement.
8. Allow the teacher to submit payment proof.
9. PlatformAdmin reviews and confirms the transfer.
10. Update the financial settlement status.

The system must prevent duplicate generation of monthly dues for the same course and billing month.

## 16.7 Monthly Statements

Teacher dashboard should show:

- Course name.
- Billing month.
- Counted students.
- Commission type.
- Commission value.
- Amount due.
- Payment status.
- Total monthly amount.

The administrator must be able to review monthly statements across teachers.

## 16.8 Commission Settlement

Teachers transfer the due amount to EduHub.

The platform stores:

- Payment amount.
- Submission time.
- Receipt image.
- Review status.
- Reviewer.
- Confirmation time.
- Review notes.

The system must preserve payment and receipt history.

Do not delete historical financial records.

---

# 17. Teacher Commission Late Payment and Suspension

## 17.1 Settlement Period

Monthly settlement is the agreed default.

The monthly billing period ends at the end of each calendar month.

The normal due date is:

`PeriodEnd + 7 Calendar Days`

The additional grace period is:

`7 Calendar Days`

## 17.2 Notifications

The system must support reminders:

- Before the due date.
- On the due date.
- After the due date.

Exact notification timing and delivery channels are not yet specified.

## 17.3 Admin Exceptions

PlatformAdmin can:

- Extend a due date.
- Grant an exception.
- Resolve or waive a specific blocking reason when appropriate.

The system must preserve who made the change and when.

## 17.4 Automatic Deactivation

If the teacher does not settle the commission after the allowed grace period:

- Automatically deactivate the TeacherSpace.
- Block student access.
- Block normal TeacherSpace operations.
- Prevent publishing and new enrollments.
- Preserve all existing data and financial history.

Do not delete the TeacherSpace merely because commission is overdue.

## 17.5 Multiple Blocking Reasons

A TeacherSpace may have multiple blocking reasons.

Examples:

- Unpaid commission.
- Expired subscription.
- Unpaid preservation fee.
- Administrative suspension.

Resolving one reason must not reactivate the space if another blocking reason remains.

Reactivate the space only after all active blocking reasons have been resolved.

Keep activation/deactivation history, including:

- Old status.
- New status.
- Reason.
- Actor.
- Timestamp.

---

# 18. Annual TeacherSpace Data Preservation

## 18.1 Purpose

At the end of each academic year, a teacher must pay to preserve the data belonging to their TeacherSpace.

This payment is separate from teacher subscription payments and monthly commission settlements.

## 18.2 Preservation Rules

Each TeacherSpace has an independent preservation record for each academic year.

PlatformAdmin configures:

- Preservation price.
- Academic year.
- Grace period.
- Active status.

The default grace period is 30 days after the academic year ends.

The grace period must be configurable.

## 18.3 Preservation Workflow

1. Academic year ends.
2. The TeacherSpace receives a preservation payment requirement.
3. Teacher submits payment proof.
4. PlatformAdmin manually reviews the proof.
5. If approved, preservation becomes Paid/Confirmed.
6. If unpaid after the grace period, the space becomes eligible for deletion according to the agreed cleanup process.

## 18.4 Preservation Receipts

- Compress uploaded proof images.
- Store them in SQL Server VARBINARY(MAX).
- Allow manual PlatformAdmin review.
- Preserve payment and review history.

## 18.5 Data Cleanup

If a TeacherSpace is not preserved:

- Its data may be permanently deleted after the applicable grace period and cleanup process.
- Cleanup must not accidentally delete data belonging to another TeacherSpace.
- Cleanup must be reliable and retryable.
- Financial history that must be retained independently must remain understandable.

The system must preserve a student's global promotion when at least one relevant TeacherSpace was successfully preserved.

---

# 19. Space Status and Blocking Management

TeacherSpace must support operational statuses such as:

- Active.
- Inactive.
- Suspended.
- Deleted.

Blocking reasons must be tracked independently.

Do not represent all suspension causes with one generic Boolean.

The administrator must be able to inspect:

- Current status.
- All active blocking reasons.
- Resolved blocking reasons.
- Status history.
- The actor responsible for changes.

---

# 20. Database Design Requirements

## 20.1 General Rules

Use SQL Server relational database design.

Every table must have a clear business purpose.

Use:

- Primary Keys.
- Foreign Keys.
- Unique Constraints.
- Check Constraints.
- Appropriate NULL/NOT NULL rules.
- Defaults where appropriate.
- Useful indexes.

## 20.2 Naming

Use clear PascalCase names.

Examples:

- People
- UserAccounts
- TeacherSpaces
- SpaceMembers
- StudyYears
- AcademicYears
- Courses
- CourseSections
- Lessons
- CourseEnrollments
- CoursePayments
- Assessments
- AssessmentQuestions
- AssessmentAttempts
- StudentAnswers
- MonthlyCourseDues

## 20.3 Relationships

Important relationship rules:

- Person and UserAccount: one-to-one.
- Teacher and TeacherSpace: one-to-one.
- TeacherSpace and SpaceMembers: one-to-many.
- Person and TeacherSpaces through memberships: many-to-many.
- TeacherSpace and Courses: one-to-many.
- Course and StudyYears: many-to-many.
- Course and CourseSections: one-to-many.
- Section and Lessons: one-to-many.
- Lesson and Videos: one-to-many.
- Course and Enrollments: one-to-many.
- Enrollment and Payment history: one-to-many where required for receipt/payment attempts.
- Course and Assessments: one-to-many.
- Assessment and Questions: one-to-many.
- Question and Options: one-to-many.
- Question and Images: one-to-many.
- Assessment and Attempts: one-to-many.
- Attempt and StudentAnswers: one-to-many.
- MonthlyCourseDue and its counted enrollment snapshots: one-to-many.

## 20.4 Financial Integrity

Financial snapshots must be immutable after generation except for legitimate administrative correction workflows.

Do not rely on current course prices or current commission settings to reconstruct historical dues.

Store the values used at the time of calculation.

Use SQL transactions for financial operations that involve multiple related database changes.

## 20.5 Indexes

Create indexes based on actual access patterns.

Important examples:

- User email lookup.
- User account type and status.
- TeacherSpace membership lookup.
- Student membership lookup.
- Courses by TeacherSpace.
- Courses by target StudyYear.
- Sections and lessons ordered by parent.
- Enrollment lookup by Course and Student.
- Enrollments by enrollment date for monthly commission calculation.
- Payments by status and date.
- Pending receipt reviews.
- Assessment attempts by student and assessment.
- Essay answers awaiting grading.
- Monthly dues by billing period and teacher/course.
- Subscription expiration.
- Preservation status.
- Unresolved blocking reasons.

Do not create indexes blindly on every column.

Avoid unnecessary indexes that slow down writes.

---

# 21. Image Storage and Background Jobs

## 21.1 Image Compression

Compress images before saving them to SQL Server.

This applies to:

- Student course-payment receipts.
- Teacher subscription receipts.
- Preservation receipts.
- Assessment question images.

Validate file type and size.

Do not trust the extension supplied by the browser.

## 21.2 Background Jobs

Implement reliable background processing for:

- Course receipt image expiration.
- Scheduled monthly commission generation.
- Subscription expiration checks.
- Overdue commission checks.
- TeacherSpace suspension.
- Preservation grace-period checks.
- Data cleanup.
- Bunny video deletion retries.

Background jobs must be safe to retry.

A job must not duplicate a monthly financial record when executed more than once.

---

# 22. Frontend Requirements

Use React.

The application should have a common frontend with role-based experiences.

## 22.1 Platform Admin Dashboard

Admin sections should cover:

- Overview.
- Users.
- Teachers.
- Students.
- TeacherSpaces.
- Roles and permissions.
- Teacher plans.
- Subscriptions.
- Subscription payments and receipts.
- Courses.
- Commission configuration.
- Monthly commission statements.
- Teacher commission receipts.
- Annual preservation records.
- Preservation receipts.
- Academic years.
- Study years.
- Suspended spaces.
- Blocking reasons.
- System settings.

## 22.2 Teacher Dashboard

Teacher sections should cover:

- Overview.
- TeacherSpace.
- Students.
- Assistants.
- Assistant permissions.
- Courses.
- Sections.
- Lessons.
- Videos.
- Enrollments.
- Student payments.
- Payment receipts.
- Discounts.
- Exams.
- Assignments.
- Questions.
- Assessment attempts.
- Essay grading.
- Posts.
- Subscription plan.
- Usage and quotas.
- Monthly commission dues.
- Commission payment history.
- Annual data preservation.

## 22.3 Student Dashboard

Student sections should cover:

- Profile.
- Current study year.
- TeacherSpaces.
- Available courses.
- Enrolled courses.
- Course content.
- Payment status.
- Receipt submission.
- Exams.
- Assignments.
- Assessment attempts.
- Grades and feedback.
- Teacher posts.

## 22.4 Assistant Dashboard

Assistant sections must depend on the permissions granted by the teacher.

Never expose restricted actions merely because the user has an Assistant account.

---

# 23. Security and Validation

The backend must validate every important operation.

Examples:

- A teacher cannot modify another teacher's courses.
- A teacher cannot review another teacher's student payments.
- A student cannot access another student's private answers.
- A student cannot access unpaid course content.
- A student cannot submit answers to an unpublished or unauthorized assessment.
- An assistant cannot execute actions without explicit permission.
- A teacher cannot modify platform-level commission settings.
- A teacher cannot manage subscription plans.
- A teacher cannot override their own quotas.
- A suspended space cannot perform normal operations.
- A user cannot access resources merely by changing an ID in an API request.

Use proper authorization checks on every protected endpoint.

---

# 24. Non-Functional Requirements

## 24.1 Performance

- Design for thousands of users.
- Use appropriate SQL indexes.
- Avoid unnecessary database queries.
- Avoid N+1 query patterns.
- Use pagination for large lists.
- Avoid loading large image/video content unnecessarily.
- Use asynchronous API operations where appropriate.

## 24.2 Reliability

- Use transactions where required.
- Make background jobs retryable.
- Avoid duplicate financial records.
- Preserve financial history.
- Prevent unauthorized cross-TeacherSpace access.

## 24.3 Maintainability

- Use readable code.
- Separate responsibilities.
- Avoid unnecessary complexity.
- Keep business rules centralized.
- Keep database operations in the Data Layer.

## 24.4 Scalability

The initial architecture must be a Modular Monolith.

Do not introduce microservices in V1.

Keep modules logically separated so the system can evolve without rewriting the entire application.

---

# 25. Implementation Workflow – STRICT REQUIREMENT

The AI developer must follow this workflow.

Do not generate the entire project in one response.

Do not skip stages.

## Phase 1 – Requirements and Database

### Task 1.1: Review This BRD

- Read the complete document.
- Identify all modules.
- Identify all business rules.
- Identify dependencies.
- Do not invent features.
- List genuinely unresolved details separately.

### Task 1.2: Finalize Logical ERD

- Design all required entities.
- Identify primary keys.
- Identify foreign keys.
- Define relationships.
- Define cardinalities.
- Define unique constraints.
- Avoid unnecessary tables.
- Do not target a specific table count.

### Task 1.3: Finalize Physical Database Design

For every table define:

- Column name.
- SQL Server data type.
- Maximum length.
- NULL/NOT NULL.
- Primary key.
- Foreign keys.
- Defaults.
- Check constraints.
- Unique constraints.
- Indexes.

### Task 1.4: Generate SQL Scripts

Create:

- Database creation script.
- Table creation scripts.
- Constraints.
- Indexes.
- Initial lookup data.
- Useful verification queries.

The scripts must be executable in SSMS.

Do not run scripts against the user's actual database without explicit permission.

### Task 1.5: Review Database

Before backend coding:

- Verify every foreign key.
- Verify all relationships.
- Verify financial history rules.
- Verify monthly commission calculations.
- Verify enrollment uniqueness.
- Verify promotion history.
- Verify receipt expiration.
- Verify image storage.
- Verify assessment grading structure.

The user must be able to approve the database before implementation proceeds.

## Phase 2 – Backend Project Structure

Backend implementation starts only after the database design and SQL script are approved.

### Task 2.1: Create the Solution

Create the three projects:

1. EduHub.Presentation
2. EduHub.Business
3. EduHub.Data

### Task 2.2: Configure References

- Presentation references Business.
- Business references Data.
- Data references neither Business nor Presentation.

### Task 2.3: Configure Database Connection

- Configure SQL Server connection strings securely.
- Do not hardcode credentials.
- Test a real connection to SQL Server.
- Use ADO.NET.

### Task 2.4: Configure Authentication Infrastructure

Implement the selected ASP.NET Core authentication approach without EF Core.

Do not implement custom password hashing.

## Phase 3 – Data Layer

Build the Data Layer file by file.

Rules:

- Each file should have a clear responsibility.
- Prefer one main class per file.
- Each class should handle the database operations for its entity or clearly related operations.
- Do not put business rules inside Data Layer.
- Use parameterized SQL commands.
- Use proper connection and command disposal.
- Use transactions when necessary.

Each file is an individual implementation task.

After creating a file:

1. Explain its responsibility.
2. Explain its important methods.
3. Explain how it connects to the database.
4. Test it.
5. Fix errors.
6. Only then proceed to the next file.

## Phase 4 – Business Layer

Build Business Layer file by file.

Rules:

- One main class per file.
- Business classes call Data Layer.
- Put calculations and validation here.
- Enforce all business rules.
- Avoid duplicate business logic.
- Keep classes readable.

Implement each module independently and test it before moving forward.

## Phase 5 – Presentation Layer / API

Build the API file by file.

For each module:

- DTOs.
- Controllers.
- Endpoints.
- Authentication requirements.
- Authorization requirements.
- Validation.
- HTTP status codes.
- Error handling.

Do not put SQL queries in controllers.

Test each endpoint.

## Phase 6 – Frontend

Build React after the backend contracts and API endpoints are available.

Work module by module.

- Authentication.
- Admin Dashboard.
- Teacher Dashboard.
- Student Dashboard.
- Assistant Dashboard.
- Courses and content.
- Payments.
- Assessments.
- Financial dashboards.

Use the actual backend API.

Do not use fake data as permanent application persistence.

## Phase 7 – Integration and Testing

Test:

- Authentication.
- Permissions.
- TeacherSpace isolation.
- Enrollment.
- Payments.
- Receipt verification.
- Image compression.
- Course access.
- Bunny Stream integration.
- Assessment grading.
- Monthly commissions.
- Subscription quotas.
- Academic promotion.
- Annual preservation.
- Suspension and reactivation.

Test critical financial and authorization rules with real SQL Server data.

---

# 26. AI Developer Instructions

These instructions are mandatory.

1. This BRD is the primary requirements reference.
2. Do not silently change approved business rules.
3. Do not invent missing requirements.
4. Do not add unnecessary tables or features.
5. Do not use EF Core.
6. Do not use another database.
7. Do not bypass the Three-Tier Architecture.
8. Do not generate the entire backend in one response.
9. Do not generate complicated code that the student cannot understand.
10. Explain each implementation task before moving to the next.
11. Keep the database and application consistent.
12. Preserve historical financial records.
13. Enforce authorization in the backend.
14. Never expose secrets.
15. Never assume a frontend check is sufficient for security.
16. Do not change existing GitHub files, branches, commits, or pull requests without the user's explicit approval.
17. Do not run destructive SQL commands against the user's database without explicit approval.
18. Do not delete historical records simply to simplify implementation.
19. Use actual SQL Server persistence.
20. When a genuine unresolved requirement blocks implementation, ask the user one focused question rather than making an unsupported assumption.

## File-by-File Development Rule

The user wants to learn while building.

Therefore:

- Do not dump 20 files at once.
- Create one logical file/task at a time.
- Explain the file.
- Let the user inspect and test it.
- Fix problems before continuing.
- Keep naming and architecture consistent.
- Do not skip ahead without approval.

---

# 27. Decisions That Remain Open

These are not reasons to stop the entire project. Implement the agreed core requirements and isolate the following details until they are needed.

| Area | Unresolved Detail |
|---|---|
| MCQ | Single correct option or multiple correct options |
| Assessments | Maximum attempts |
| Assessments | Time limits and question randomization |
| Assignments | Whether students can upload answer files/images |
| Essay grading | Exact grading interface and feedback workflow |
| Payments | Exact external gateway/provider integration |
| Commission | Exact re-enrollment treatment if a student leaves and joins again in a later month |
| Commission | Exact notification timing and delivery channels |
| Subscriptions | Exact payment provider and workflow details |
| Preservation | Whether multiple payment attempts are required |
| Videos | Exact available Bunny encoding and quality settings |
| Retention | General retention and personal-data anonymization policy |

Do not block unrelated implementation work because these details are open.

Use simple, extensible designs without inventing unnecessary functionality.

---

# 28. Final Project Acceptance Criteria

EduHub V1 is considered functionally complete when:

1. Users can securely register and authenticate.
2. PlatformAdmin can manage the platform.
3. Each teacher owns one TeacherSpace.
4. Teachers can manage students and assistants.
5. Assistant permissions are individually configurable.
6. Egyptian grades and academic years are supported.
7. Student grade history is preserved.
8. Courses can target multiple grades.
9. Courses contain sections and lessons.
10. Teachers can publish incomplete courses and add content later.
11. Videos are securely managed through Bunny Stream.
12. Students can enroll Online or Offline.
13. Student course payments go directly to teachers.
14. Teachers can review payment receipts.
15. Confirmed payments unlock course access.
16. Discounts work correctly.
17. Exams and assignments can be created.
18. Multiple-choice and True/False questions are automatically graded.
19. Essay questions are manually graded by teachers.
20. Question images are compressed before storage.
21. Students can submit assessment attempts and answers.
22. Teachers can publish audience-targeted posts.
23. Admin can manage teacher subscription plans.
24. Teacher quotas are enforced by the backend.
25. Platform commission can be percentage-based or fixed per student.
26. Monthly commission is calculated according to the agreed enrollment counting rule.
27. Teachers can submit commission payment proof.
28. Unpaid commissions can trigger warnings and space suspension.
29. Annual data preservation works independently for every TeacherSpace.
30. Student promotion follows the global preservation rule.
31. Space blocking reasons are tracked independently.
32. Historical financial records remain preserved.
33. All modules use the required SQL Server, ADO.NET, and Three-Tier architecture.

---

**END OF EDUHUB BRD – VERSION 1.0**

This document defines the approved V1 requirements. Any new feature or change to an approved rule must be discussed with the user before implementation.