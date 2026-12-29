# EduHub — Approved Decisions

This file records user-approved clarifications to `BRD.md`. If the original BRD lists one of these items as open, this decision supersedes that open-item note. New decisions must be added only when the user explicitly approves them.

## Repository and workflow

- Current repository: `https://github.com/Tomas-123s/EduHub.git`.
- Use readable, beginner-friendly C#; avoid advanced features and unnecessary abstractions.
- Backend has three projects: `EduHub.Presentation`, `EduHub.Business`, and `EduHub.Data`, with dependencies flowing Presentation → Business → Data.
- Build in small, reviewable steps. Present the complete logical ERD before physical SQL Server design. Wait for approval at each major stage.
- Do not use EF Core; use SQL Server and ADO.NET.

## Accounts

- `People`: `PersonId`, `FullName`, `Phone`, optional `Email`, `CreatedAt`, `UpdatedAt`.
- `UserAccounts`: `UserAccountId`, `PersonId`, `Username / LoginPhone`, `NormalizedEmail`, `PasswordHash`, `AccountType`, `AccountStatus`, `CreatedAt`, `UpdatedAt`, `LastLoginAt`.
- Phone is the primary login and is unique after normalization. Email is optional and unique when present.
- Account types are Teacher, Student, and Assistant. PlatformAdmin is a global role, not an account type.
- Do not add unrequested personal fields.

## Membership and course enrollment history

- Every new join to a TeacherSpace creates a new `SpaceMembers` record. Never reactivate an old membership row or erase its history.
- A person may have only one active membership in a TeacherSpace at a time.
- Re-enrolling in a course creates a new `CourseEnrollments` record. Retain previous enrollment records and allow only one active enrollment for the same student/course at a time.

## Course commission (superseded by the 2026-12-30 usage-fee update below)

- PlatformAdmin configures commission per course: a percentage of original course price or a fixed amount per student.
- A student is commission-counted only once per course over the lifetime of that course, on the student's first enrollment.
- The first enrollment counts in that calendar month, including enrollment late in the month. Continuing enrollment and later re-enrollment do not create another commission.
- A commission-setting change applies only to students counted for the first time after the change. Preserve the course price and commission setting used for each student's calculation.

## Payment proofs and images (new gateway-based flows supersede the applicable older bullets below)

- Every proof submission is a separate record. Never replace an older attempt.
- Allow at most one proof pending review for a financial obligation at a time. After rejection, another proof may be submitted; preserve all attempts and review outcomes.
- Compress images before storage and save them in SQL Server as `VARBINARY(MAX)`.
- Delete an image seven days after acceptance or rejection, retaining payment and review metadata.
- These proof/image rules continue to apply only to workflows that still use manual proofs, including annual preservation and retained historical records.
- The earlier Fawry/Vodafone Cash proof review for new student Online course payments and teacher-recorded offline cash are superseded by the approved gateway, coupon, and usage-fee rules below.

## Assessments

- MCQ has exactly one correct option.
- Maximum attempts defaults to one.
- Time limit is optional; no limit applies when unset.
- Question and option order are not randomized by default.
- Student file uploads are not supported in V1. Submitted answers cannot be edited.
- Assessment availability time is optional.
- Correct answers are not revealed automatically. A teacher may reveal them after the assessment ends and grading is complete.
- Essays are manually graded. Mixed auto/manual assessments remain Partially Graded until essay grading is complete.

## Retention, deletion, settings, and authorization

- Do not automatically delete or anonymize personal data before a separate retention policy is defined.
- TeacherSpace deletion is staged and respects annual preservation and the grace period. Retain required financial and historical records, including snapshots of relevant names, identifiers, amounts, and dates. Deleting one space must not delete another space's data.
- Do not add a generic `SystemSettings` table in V1. Store each setting with its relevant feature.
- In TeacherSpace authorization, role permissions are the base; individual Allow adds a permission; individual Deny overrides role and Allow. PlatformAdmin permissions are separate. Check every protected API operation on the server.

## Authentication tokens (approved update)

- Access JWT expires after **15 minutes** (`Jwt:ExpiryMinutes = 15`).
- Refresh tokens are enabled with a **7-day** default lifetime (`Jwt:RefreshTokenExpiryDays = 7`).
- Store only the **SHA-256 hash** of each refresh token in `dbo.RefreshTokens`. Rotate refresh tokens atomically on every `/api/auth/refresh` call and revoke them on `/api/auth/logout`.

## V1 Roles and Permissions seed

- Global role: `PlatformAdmin`.
- TeacherSpace roles: `Student`, `Assistant` (no default permissions for `Assistant`).
- Seeded TeacherSpace permission keys: `courses.manage`, `content.manage`, `videos.manage`, `enrollments.manage`, `payments.review`, `discounts.manage`, `assessments.manage`, `assessments.grade`, `posts.manage`, `members.manage`.

## Frontend decisions

- Stack: **React + TypeScript + Vite + Tailwind CSS + React Router**.
- Language and direction: **Arabic (`RTL`, `dir="rtl"`, `lang="ar"`)** with Cairo font.
- Visual identity: light theme with blue/teal palette and custom `EduHub` SVG logo (`Frontend/public/eduhub-logo.svg`).
- Frontend calls the real ASP.NET Core API (with automatic refresh on `401`) and never uses fake data or stores secrets.

## Account creation restriction (approved update)

- Public registration (`POST /api/auth/register`) is restricted to **Student** accounts only. Attempts to self-register as `Teacher` or `Assistant` must be rejected by the backend (`403 Forbidden`).
- **Teacher** accounts may only be created by **PlatformAdmin** (`POST /api/auth/admin/teachers`).
- **Assistant** accounts may only be created by the **TeacherSpace owner** (or **PlatformAdmin**) via `POST /api/teacher-spaces/{teacherSpaceId}/members/assistant`, which creates the account and immediately links it to that space with the `Assistant` role (no default permissions).
- **One-time invite links (`dbo.AccountInvitations`):** `PlatformAdmin` can generate a one-time invite link for a Teacher (`POST /api/invites/teacher`), and a `TeacherSpace` owner can generate a one-time invite link for an Assistant (`POST /api/invites/assistant/{teacherSpaceId}`). Invite tokens are stored as SHA-256 hashes only, expire automatically (default 72 hours), and can only be used once via `/invite/:token` (`POST /api/invites/accept`).

## Email verification and password reset (approved update)

- Email is **required** for public Student registration (`POST /api/auth/register`). Accounts start as `Pending` until verified.
- A 6-digit OTP code (SHA-256 hashed in `dbo.EmailVerificationCodes`, 10-minute expiry, max 5 attempts) is sent for both **Email Verification** (`POST /api/auth/verify-email`, `POST /api/auth/resend-verification`) and **Password Reset** (`POST /api/auth/forgot-password`, `POST /api/auth/reset-password`).
- SMTP credentials are stored in User Secrets / environment variables (`Email:*`), never in source control. In `Development`, when SMTP is not configured, the email content is logged to the backend console.

## Teacher subscription plans (superseded by the 2026-12-30 usage-fee update below)

- Plans define duration in **months** (`DurationMonths`, synced to `DurationDays = DurationMonths * 30` for compatibility).
- Plans separate **offline student limit** (`MaxOfflineStudents`, **no fee**) and **online student limit** (`MaxOnlineStudents`) with an explicit **per-online-student fee** (`OnlineStudentFee`) and fee type (`OnlineStudentFeeType`: `Fixed` or `Percentage`, max 100%).
- Plans define allowed video storage in GB (`MaxStorageGB`). Every uploaded video records `ProviderStorageGB`, and `CoursesController.CreateVideo` enforces the active subscription's storage quota via `QuotaService.CanAddAsync`.
- **Automatic commission calculation:** Offline enrollments incur **no platform fee**. Online enrollments automatically calculate the fee from the teacher's active `TeacherPlan` (`OnlineStudentFeeType` + `OnlineStudentFee`) as a lifetime snapshot on first enrollment. Per-course `CourseCommissionSettings` remains available only as an optional manual override.

## Teacher plan discounts (historical only; superseded for new activity by the 2026-12-30 usage-fee update below)

- PlatformAdmin can create and deactivate discount offers for a specific `TeacherPlan`.
- Offers support `Fixed` and `Percentage` discount values. A subscription payment uses at most one offer, and its final amount cannot be negative.
- Each offer uses exactly one availability mode: a maximum number of uses per teacher, or a date range. The two modes cannot be combined on one offer.
- For the per-teacher mode, one pending or confirmed `TeacherSubscriptionPayment` using the offer counts as one use for that TeacherSpace; a cancelled payment does not count. Multiple receipt attempts for the same payment do not add uses.
- Subscription payment history snapshots the original plan price, offer identifier, discount type and value, discount amount, and final amount. Changing or deactivating an offer does not change existing payment records.
- Discounts apply only to teacher plan subscription payments. This does not add automatic recurring charges.

## Teacher platform usage fees and offline coupons (approved update, 2026-12-30)

This update supersedes the prior course-commission and teacher-plan fee rules for new activity. Preserve all historical plan, subscription, discount, commission, payment, and settlement records; do not delete or rewrite financial history.

- Teacher plans and teacher subscription purchases are discontinued for new activity. PlatformAdmin no longer creates, sells, renews, or discounts teacher plans.
- Online course payments, offline coupon-batch purchases, and outstanding video-fee settlements use EduHub's selected payment gateway. The previous student Online Fawry/Vodafone Cash proof-review workflow and offline cash recording workflow are superseded for new course-payment activity. The gateway/provider remains unselected.
- PlatformAdmin controls three usage-fee settings from the admin dashboard: the unit price of an offline access coupon, the online course payment fee (fixed EGP amount or percentage), and the fixed EGP fee per successfully uploaded video. A setting change applies to future charge events only; each event stores an immutable setting and amount snapshot.
- A teacher prepays for an exact quantity of offline coupons through the selected payment gateway. Only after payment is confirmed does the system issue that quantity of unique, single-use codes tied to the teacher's TeacherSpace. Redeeming one code grants the student Offline access to that TeacherSpace for one month starting at redemption. Batch payment is not charged again later.
- Each successful Online student course payment is split by the payment gateway: EduHub receives the configured platform fee and the teacher receives the remainder. The percentage is calculated against the amount charged for that online course payment. Provider-specific support must be verified before implementation; no provider is selected yet.
- Each successfully completed video upload creates one fixed video fee for the teacher using the current fee snapshot. Failed upload attempts create no fee.
- Video fees are grouped into monthly TeacherSpace statements. Teachers pay outstanding video-fee balances through the gateway. Offline coupon batch payments and online platform shares are recorded for reconciliation and are not charged again as statement balances.
- Payment confirmations and retries must be idempotent. Preserve gateway transaction references and historical fee, payment, redemption, and settlement snapshots.
- The fate of former plan-based student/video/storage/course quotas is unresolved: do not remove them or create replacement global quotas until the user decides. The policy for overdue video balances (due date, warnings, grace period, and whether they can block a TeacherSpace) is also unresolved.
- Annual data-preservation fees remain a separate financial obligation under their existing rules.
- Existing manual proof, review, and receipt-retention decisions continue to apply only to financial workflows that still use payment proofs, including annual preservation and retained historical records.
