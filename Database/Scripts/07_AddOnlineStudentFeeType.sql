/*
    EduHub - Add OnlineStudentFeeType column to dbo.TeacherPlans
    Allows PlatformAdmin to choose whether OnlineStudentFee is Fixed (EGP) or Percentage (%).
    Safe to run multiple times (idempotent).
*/
USE EduHub;
GO

IF COL_LENGTH(N'dbo.TeacherPlans', N'OnlineStudentFeeType') IS NULL
BEGIN
    ALTER TABLE dbo.TeacherPlans
        ADD OnlineStudentFeeType NVARCHAR(20) NOT NULL
            CONSTRAINT DF_TeacherPlans_OnlineStudentFeeType DEFAULT (N'Fixed');
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_TeacherPlans_OnlineStudentFeeType')
BEGIN
    ALTER TABLE dbo.TeacherPlans
        ADD CONSTRAINT CK_TeacherPlans_OnlineStudentFeeType
            CHECK (OnlineStudentFeeType IN (N'Fixed', N'Percentage'));
END
GO
