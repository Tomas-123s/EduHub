/* Allows an exam to lock one later course section until the student reaches a score. */
USE [EduHub];
GO

IF OBJECT_ID(N'dbo.AssessmentSectionGates', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AssessmentSectionGates
    (
        AssessmentId BIGINT NOT NULL CONSTRAINT PK_AssessmentSectionGates PRIMARY KEY,
        CourseSectionId BIGINT NOT NULL,
        RequiredScorePercentage DECIMAL(5,2) NOT NULL,
        CreatedAt DATETIME2(0) NOT NULL
            CONSTRAINT DF_AssessmentSectionGates_CreatedAt DEFAULT SYSUTCDATETIME(),
        UpdatedAt DATETIME2(0) NOT NULL
            CONSTRAINT DF_AssessmentSectionGates_UpdatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT UQ_AssessmentSectionGates_CourseSection UNIQUE (CourseSectionId),
        CONSTRAINT FK_AssessmentSectionGates_Assessments FOREIGN KEY (AssessmentId)
            REFERENCES dbo.Assessments(AssessmentId),
        CONSTRAINT FK_AssessmentSectionGates_CourseSections FOREIGN KEY (CourseSectionId)
            REFERENCES dbo.CourseSections(CourseSectionId),
        CONSTRAINT CK_AssessmentSectionGates_Percentage CHECK (RequiredScorePercentage BETWEEN 0 AND 100)
    );
END;
GO

IF EXISTS
(
    SELECT 1 FROM sys.key_constraints
    WHERE name = N'UQ_AssessmentAttempts_OneAttempt'
      AND parent_object_id = OBJECT_ID(N'dbo.AssessmentAttempts')
)
BEGIN
    ALTER TABLE dbo.AssessmentAttempts
        DROP CONSTRAINT UQ_AssessmentAttempts_OneAttempt;
END;
GO

IF EXISTS
(
    SELECT 1 FROM sys.check_constraints
    WHERE name = N'CK_AssessmentAttempts_Number'
      AND parent_object_id = OBJECT_ID(N'dbo.AssessmentAttempts')
)
BEGIN
    ALTER TABLE dbo.AssessmentAttempts
        DROP CONSTRAINT CK_AssessmentAttempts_Number;
END;
GO

ALTER TABLE dbo.AssessmentAttempts
    ADD CONSTRAINT CK_AssessmentAttempts_Number CHECK (AttemptNumber >= 1);
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE name = N'UX_AssessmentAttempts_AttemptNumber'
      AND object_id = OBJECT_ID(N'dbo.AssessmentAttempts')
)
BEGIN
    CREATE UNIQUE INDEX UX_AssessmentAttempts_AttemptNumber
        ON dbo.AssessmentAttempts(AssessmentId, CourseEnrollmentId, AttemptNumber);
END;
GO

SELECT N'AssessmentSectionGates' AS ObjectName WHERE OBJECT_ID(N'dbo.AssessmentSectionGates', N'U') IS NOT NULL;
SELECT name AS AttemptIndex, is_unique
FROM sys.indexes
WHERE object_id = OBJECT_ID(N'dbo.AssessmentAttempts')
  AND name = N'UX_AssessmentAttempts_AttemptNumber';
GO
