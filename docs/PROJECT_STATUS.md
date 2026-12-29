# EduHub — Project Status

## Current phase

Implementation of the teacher usage-fee model (core backend and frontend paths implemented; external merchant setup and database application remain).

## Current task

On 2026-12-30, the user requested replacing new teacher plans/subscriptions and the old commission model with prepaid offline coupons, split online course payments, and per-video fees. Existing legacy financial history is retained. The user asked to defer further BRD changes until the end of implementation. `Database/Scripts/10_AddUsageBasedTeacherFees.sql` is prepared but has not been run against SQL Server. The implementation now includes offline coupon checkout/redemption, Paymob payment intentions and verified callbacks, configured online course split settlement, per-video fee snapshots, monthly statements, and statement checkout. ASP.NET and React build checks succeeded. No live Paymob transaction or database workflow has been exercised.

## Completed and verified

### Teacher usage-fee update
- Added admin-configurable offline coupon, online platform fee, and per-video fee settings with immutable charge snapshots.
- Added prepaid Paymob coupon checkout, one-time code storage (hash plus encrypted printable copy), one-month membership redemption, and repeated-use protection.
- Added Paymob online course split checkout, teacher connected-account configuration, HMAC-verified normal/split callbacks, and persisted Paymob order-to-payment matching.
- Added monthly video-fee statement generation, teacher viewing, and Paymob statement payment that marks its video fees paid after callback confirmation.
- Frontend build succeeded with `npm.cmd --prefix Frontend run build`. Backend build succeeded with zero warnings/errors using a temporary output directory because the running API holds the default output files.
- Prepared `Database/Scripts/10_AddUsageBasedTeacherFees.sql`; it has not been run against SQL Server. No live Paymob sandbox transaction was run.

### Database (SQL Server — `EduHub`)
- Logical ERD approved and physical schema created (`Database/Scripts/01_CreateEduHub.sql`).
- Added `dbo.RefreshTokens` table (`Database/Scripts/02_AddRefreshTokens.sql`) and executed against local `EduHub` (49 total `dbo` base tables).
- Seeded 12 Egyptian `StudyYears`.
- Seeded V1 `Roles` (3: `PlatformAdmin`, `Student`, `Assistant`) and `Permissions` (10 `TeacherSpace` keys) via `Database/Scripts/03_SeedRolesAndPermissions.sql` and executed against local `EduHub`.

### Backend (`Backend/EduHub.Data`, `EduHub.Business`, `EduHub.Presentation`)
- `EduHub.Data`: 49 ADO.NET models (`async/await`, `CancellationToken`, `DatabaseTransaction` overloads, `SqlErrorHelper`), including `RefreshToken`.
- `EduHub.Business`: 30 domain services plus `InputValidator`, `PagedResult`, `ReceiptImageProcessor`, and `RefreshTokenService`.
  - Wrapped `AccountService.RegisterAsync` in `DatabaseTransaction` with `SqlErrorHelper.IsUniqueViolation`.
  - Added paged methods `AssessmentService.GetPageByCourseAsync` and `TeacherPostService.GetPageForOwnerAsync`.
- `EduHub.Presentation`:
  - `Program.cs` configured with DI, HTTPS redirection/HSTS, CORS (`EduHubCors` for `http://localhost:5173` and `https://localhost:5173`), JWT Bearer authentication (15-minute access tokens), and Refresh Token rotation/revocation (7-day expiry, SHA-256 hashed in SQL Server).
  - Infrastructure helpers: `JwtSettings`, `JwtTokenService`, `ClaimsPrincipalExtensions`, `ApiExceptionMiddleware`, `SpacePermissions`, `ApiAccessHelper`, `FormFileHelper`, `ReceiptImageCleanupWorker`.
  - 7 DTO files and 14 API controllers plus anonymous `/health`.
  - Server-side authorization checks enforced across `CoursesController`, `EnrollmentsController`, `CoursePaymentsController`, `AssessmentsController`, and `SpaceMembersController` using `SpacePermissions` and `ApiAccessHelper`.
  - Local User Secrets configured outside source control (`ConnectionStrings:EduHub` and `Jwt:SigningKey`).
- Backend build verification: `dotnet build Backend/EduHub.Presentation/EduHub.Presentation.csproj --no-restore -m:1 /p:UseSharedCompilation=false` succeeded with zero warnings and zero errors.
- Runtime read-only smoke tests passed against local SQL Server:
  - `GET /health` → `200 OK`
  - `GET /api/study-years` → `200 OK` (12 seeded StudyYears)
  - `OPTIONS /api/study-years` (CORS preflight) → `204 No Content`
  - `GET /api/auth/me` (unauthenticated) → `401 Unauthorized`
  - `POST /api/auth/login` (invalid credentials) → `401 Unauthorized`
  - `POST /api/auth/refresh` (invalid token) → `401 Unauthorized`

### Frontend (`Frontend/`)
- Scaffolded React 19 + TypeScript + Vite 7 + Tailwind CSS 4 + React Router 7 + `lucide-react`.
- Full Arabic **RTL** (`lang="ar"`, `dir="rtl"`) with Cairo font and blue/teal education palette.
- Custom vector **EduHub logo** (`Frontend/public/eduhub-logo.svg`) used as favicon and via `src/components/EduHubLogo.tsx`.
- API client (`src/api/client.ts`) with `Authorization: Bearer` header and single-flight automatic refresh on `401` via `POST /api/auth/refresh`.
- `AuthContext` and `ProtectedRoute` enforcing role-based access (`Student`, `Teacher`, `Assistant`, `PlatformAdmin`).
- Implemented pages connected to the real API:
  - `LandingPage`, `LoginPage`, `RegisterPage` (loads real StudyYears from `/api/study-years`), `ProfilePage`.
  - `AppShell` (responsive RTL sidebar + topbar).
  - `StudentDashboard` (overview + profile).
  - `TeacherDashboard` (create/view TeacherSpace, quota overview, courses list/create, posts list/create, profile).
  - `AdminDashboard` (TeacherSpaces overview, plans count, profile).
- Frontend verification: `npm.cmd --prefix Frontend install` (`0 vulnerabilities`) and `npm.cmd --prefix Frontend run build` (`tsc -b && vite build`) succeeded with 0 errors.

## How to run locally

- Backend API: `dotnet run --project Backend/EduHub.Presentation/EduHub.Presentation.csproj`
- Frontend dev server: `npm.cmd --prefix Frontend run dev` (opens on `http://localhost:5173`)
- API base URL env var: see `Frontend/.env.example` (`VITE_API_BASE_URL=https://localhost:7119`).

## Completed in Phase 7

- Shared UI & types: `src/types/api.ts`, `AlertBanner`, `StatusBadge`, `ReceiptList`.
- Teacher screens (`src/pages/teacher/`): `TeacherCourseDetailPage` (publish/unpublish/soft-delete, sections, lessons, videos), `TeacherDiscountsPage`, `TeacherPaymentsPage` (offline cash confirmation & receipt review), `TeacherAssessmentsPage` (create/publish/reveal, questions, essay grading), `TeacherMembersPage` (add/end members & Allow/Deny overrides).
- Student screens (`src/pages/student/`): `StudentSpacesPage` (browse published courses, enroll Online/Offline, create payment, upload receipt, visible posts), `StudentEnrollmentsPage` (course content & published assessments), `StudentAssessmentPage` (start attempt, answer MCQ/TrueFalse/Essay, submit & view result).
- Admin screens (`src/pages/admin/`): `AdminSpacesPage` (blocking reasons & quota overrides), `AdminPlansPage`, `AdminCommissionsPage`, `AdminPreservationPage`, `AdminAcademicPage`, `AdminRolesPage`.
- Updated `TeacherDashboard`, `StudentDashboard`, and `AdminDashboard` with full sidebar navigation and nested routes.
- Frontend verification: `npm.cmd --prefix Frontend run build` (`tsc -b && vite build`) succeeded with zero errors (`dist/assets/index-*.js`).

## Completed in Phase 8 (Integration & Security Testing)

- Executed live HTTP end-to-end tests against the running ASP.NET Core Web API (`EduHub.Presentation`) and local SQL Server `EduHub` database — **55/55 checks passed (0 failed)**:
  - **Part 1 (37 passed):** health, 12 StudyYears, unauthenticated `401`, register Teacher 1/Teacher 2/Student 1/Assistant 1, duplicate phone `409`, wrong password `401`, valid login with ~15-minute access JWT, refresh token rotation (`200`), reuse of revoked old refresh token (`401`), logout revocation (`204`), refresh after logout (`401`), admin boundary `403` for student/teacher, TeacherSpace/Course/Section/Lesson creation & publishing, cross-teacher edit `403`, student delete `403`, Assistant default-denied (`403`) → `Allow` (`204`) → `Deny` overrides `Allow` (`403`), and exam/question creation & publishing.
  - **Part 2 (18 passed):** PlatformAdmin role assignment, course commission configuration (`201`, required before enrollment), student Online enrollment (`201`), VodafoneCash payment creation (`201`), valid PNG receipt upload (`201`), cross-teacher receipt review blocked (`403`), owner accepts receipt (`204`), posts audience visibility after active Online enrollment (`OnlineOnly` + `Both` == 2, `OfflineOnly` hidden), mixed TrueFalse + Essay assessment attempt (`PartiallyGraded`), cross-teacher essay grading blocked (`403`), owner grades essay (`Complete`), and PlatformAdmin TeacherPlan creation (`201`).
- Cleaned up all synthetic E2E test rows inside a transaction and verified clean database counts (`People: 0`, `UserAccounts: 0`, `TeacherSpaces: 0`, `Courses: 0`, `RefreshTokens: 0`, `StudyYears: 12`, `Roles: 3`, `Permissions: 10`).
- Verified Frontend production build (`npm.cmd --prefix Frontend run build` — `tsc -b && vite build` passed with 0 errors).

## Next task

Apply the reviewed database script in SSMS, configure Paymob credentials and connected merchant accounts outside source control, then exercise sandbox payment callbacks end-to-end. Do not run SQL scripts against the user's database. Update the BRD only when the user asks.

## Current blocking decisions

- Paymob split-amount capability must be enabled, and platform/teacher connected merchant IDs plus credentials must be configured outside source control.
- Coupon expiry/refund rules and whether one month means 30 days or a calendar month remain unspecified.

## Notes

- Git working tree has uncommitted changes (no commit/push was requested yet).
- When the first PlatformAdmin account is registered, assign it the `PlatformAdmin` global role in `dbo.UserRoles`.
