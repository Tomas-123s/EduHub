# EduHub — Project Status

## Current phase

Phase 6 — API / Presentation layer (complete; runtime smoke-tested).

## Current task

Review Phase 6 completion before starting Phase 7 (React frontend).

## Completed

- Read the complete BRD.
- Produced and received user approval for the logical ERD in the conversation.
- Recorded the user's clarifications in `DECISIONS.md`.
- Added project-wide AI instructions and the BRD to the repository.
- Prepared `PHYSICAL_DATABASE_DESIGN.md`, `Database/Scripts/01_CreateEduHub.sql`, and `Database/Scripts/02_AddRefreshTokens.sql`.
- Created the `EduHub` database schema on the local SQL Server (49 application tables including `dbo.RefreshTokens`, 12 seeded StudyYears).
- Created `EduHub.sln` and the three .NET 10 projects under `Backend/` (`EduHub.Presentation` → `EduHub.Business` → `EduHub.Data`).
- Completed `EduHub.Data` (49 ADO.NET models with `async/await`, `CancellationToken`, `DatabaseTransaction` overloads, and `SqlErrorHelper`).
- Completed `EduHub.Business` (30 domain services plus `InputValidator`, `PagedResult`, `ReceiptImageProcessor`, and `RefreshTokenService`).
- Completed `EduHub.Presentation`:
  - `Program.cs` with DI, HTTPS redirection/HSTS, CORS (`EduHubCors` for configured origins), JWT Bearer authentication (15-minute access tokens), and Refresh Token rotation/revocation (7-day expiry, SHA-256 hashed in SQL Server).
  - Infrastructure helpers (`JwtSettings`, `JwtTokenService`, `ClaimsPrincipalExtensions`, `ApiExceptionMiddleware`, `ApiAccessHelper`, `FormFileHelper`, `ReceiptImageCleanupWorker`).
  - 7 DTO files and 14 API controllers covering all approved V1 domains plus anonymous `/health`.
- Configured local User Secrets (`ConnectionStrings:EduHub` and `Jwt:SigningKey`) outside source control.
- Built `EduHub.Data`, `EduHub.Business`, and `EduHub.Presentation` with zero warnings and zero errors.

## Remaining before Phase 7

- Run full end-to-end authenticated write tests (register, login, refresh, logout, payments, assessments) once test accounts are approved.
- Optionally commit the current working tree changes.

## Next task

Begin Phase 7 — React frontend against the implemented API contracts.

## Not started

- Frontend implementation.

## Verification

- SQL Server read-only check confirmed 49 `dbo` base tables including `dbo.RefreshTokens` and its columns/indexes.
- `dotnet build Backend/EduHub.Presentation/EduHub.Presentation.csproj --no-restore -m:1 /p:UseSharedCompilation=false` succeeded with zero warnings and zero errors.
- Runtime smoke tests passed against local SQL Server without modifying any rows:
  - `GET /health` → `200 OK`
  - `GET /api/study-years` → `200 OK` (returned 12 seeded StudyYears via ADO.NET)
  - `OPTIONS /api/study-years` (CORS preflight) → `204 No Content` with `Access-Control-Allow-Origin` header
  - `GET /api/auth/me` (unauthenticated) → `401 Unauthorized`
  - `POST /api/auth/login` (invalid credentials) → `401 Unauthorized`
  - `POST /api/auth/refresh` (invalid token) → `401 Unauthorized`
