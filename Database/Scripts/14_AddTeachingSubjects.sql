/* Stage-specific teaching subjects. Safe to run again. */
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.TeachingSubjects', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TeachingSubjects
    (
        TeachingSubjectId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TeachingSubjects PRIMARY KEY,
        Stage NVARCHAR(20) NOT NULL,
        SubjectName NVARCHAR(100) NOT NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_TeachingSubjects_IsActive DEFAULT (1),
        CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_TeachingSubjects_CreatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT CK_TeachingSubjects_Stage CHECK (Stage IN (N'Primary', N'Preparatory', N'Secondary')),
        CONSTRAINT UQ_TeachingSubjects_StageSubject UNIQUE (Stage, SubjectName)
    );
END;

INSERT dbo.TeachingSubjects (Stage, SubjectName)
SELECT stages.Stage, subjects.SubjectName
FROM (VALUES (N'Primary'), (N'Preparatory')) AS stages(Stage)
CROSS JOIN (VALUES
    (N'اللغة العربية'),
    (N'اللغة الإنجليزية'),
    (N'الرياضيات'),
    (N'العلوم'),
    (N'الدراسات الاجتماعية')
) AS subjects(SubjectName)
WHERE NOT EXISTS
(
    SELECT 1 FROM dbo.TeachingSubjects existing
    WHERE existing.Stage = stages.Stage AND existing.SubjectName = subjects.SubjectName
);

COMMIT TRANSACTION;
GO

SELECT Stage, SubjectName
FROM dbo.TeachingSubjects
WHERE Stage IN (N'Primary', N'Preparatory') AND IsActive = 1
ORDER BY Stage, SubjectName;
