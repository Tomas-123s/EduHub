/*
    EduHub - Extend dbo.TeacherPlans with months duration, offline/online student limits, and online student fee.
    Safe to run multiple times (idempotent).
    Offline students have no platform fee. Video storage uses the existing MaxStorageGB column.
*/
USE EduHub;
GO

IF COL_LENGTH(N'dbo.TeacherPlans', N'DurationMonths') IS NULL
BEGIN
    ALTER TABLE dbo.TeacherPlans
        ADD DurationMonths SMALLINT NULL;
END
GO

IF COL_LENGTH(N'dbo.TeacherPlans', N'MaxOfflineStudents') IS NULL
BEGIN
    ALTER TABLE dbo.TeacherPlans
        ADD MaxOfflineStudents INT NULL;
END
GO

IF COL_LENGTH(N'dbo.TeacherPlans', N'MaxOnlineStudents') IS NULL
BEGIN
    ALTER TABLE dbo.TeacherPlans
        ADD MaxOnlineStudents INT NULL;
END
GO

IF COL_LENGTH(N'dbo.TeacherPlans', N'OnlineStudentFee') IS NULL
BEGIN
    ALTER TABLE dbo.TeacherPlans
        ADD OnlineStudentFee DECIMAL(12, 2) NOT NULL
            CONSTRAINT DF_TeacherPlans_OnlineStudentFee DEFAULT (0);
END
GO

-- Backfill DurationMonths for existing plans (e.g. 30 days -> 1 month)
UPDATE dbo.TeacherPlans
SET DurationMonths = CASE
    WHEN DurationDays <= 0 THEN 1
    ELSE CAST(CEILING(DurationDays / 30.0) AS SMALLINT)
END
WHERE DurationMonths IS NULL;
GO

-- Add check constraints if not already present
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_TeacherPlans_DurationMonths')
BEGIN
    ALTER TABLE dbo.TeacherPlans
        ADD CONSTRAINT CK_TeacherPlans_DurationMonths CHECK (DurationMonths IS NULL OR DurationMonths > 0);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_TeacherPlans_MaxOfflineStudents')
BEGIN
    ALTER TABLE dbo.TeacherPlans
        ADD CONSTRAINT CK_TeacherPlans_MaxOfflineStudents CHECK (MaxOfflineStudents IS NULL OR MaxOfflineStudents >= 0);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_TeacherPlans_MaxOnlineStudents')
BEGIN
    ALTER TABLE dbo.TeacherPlans
        ADD CONSTRAINT CK_TeacherPlans_MaxOnlineStudents CHECK (MaxOnlineStudents IS NULL OR MaxOnlineStudents >= 0);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_TeacherPlans_OnlineStudentFee')
BEGIN
    ALTER TABLE dbo.TeacherPlans
        ADD CONSTRAINT CK_TeacherPlans_OnlineStudentFee CHECK (OnlineStudentFee >= 0);
END
GO
