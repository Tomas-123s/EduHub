# EduHub — Project Status

## Current phase

Phase 7 — React frontend (screens implemented and production build verified).

## Current task

Proceed to Phase 8 — end-to-end integration and security testing against the live backend and SQL Server database.

## Completed and verified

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

## Next task

Begin Phase 8 — end-to-end integration and security testing (register/login/refresh/logout, course purchase & receipt approval, assessment grading, assistant permissions, and admin workflows).

## Notes

- Git working tree has uncommitted changes (no commit/push was requested yet).
- When the first PlatformAdmin account is registered, assign it the `PlatformAdmin` global role in `dbo.UserRoles`.
