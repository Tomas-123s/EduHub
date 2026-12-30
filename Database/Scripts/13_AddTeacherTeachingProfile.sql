/* One subject per teacher and supported school stages. Safe to run again. */
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF COL_LENGTH(N'dbo.TeacherProfiles', N'SubjectName') IS NULL
    ALTER TABLE dbo.TeacherProfiles ADD SubjectName NVARCHAR(100) NULL;

IF OBJECT_ID(N'dbo.TeacherTeachingStages', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TeacherTeachingStages
    (
        PersonId BIGINT NOT NULL,
        Stage NVARCHAR(20) NOT NULL,
        CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_TeacherTeachingStages_CreatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_TeacherTeachingStages PRIMARY KEY (PersonId, Stage),
        CONSTRAINT FK_TeacherTeachingStages_TeacherProfiles FOREIGN KEY (PersonId) REFERENCES dbo.TeacherProfiles(PersonId),
        CONSTRAINT CK_TeacherTeachingStages_Stage CHECK (Stage IN (N'Primary', N'Preparatory', N'Secondary'))
    );
END;

COMMIT TRANSACTION;
GO

SELECT COLUMN_NAME, DATA_TYPE, CHARACTER_MAXIMUM_LENGTH
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_SCHEMA = N'dbo' AND TABLE_NAME = N'TeacherProfiles' AND COLUMN_NAME = N'SubjectName';
SELECT name AS TableName FROM sys.tables WHERE schema_id = SCHEMA_ID(N'dbo') AND name = N'TeacherTeachingStages';
