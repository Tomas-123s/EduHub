/*
    Adds teacher space descriptions and one editable 1-to-5 star rating
    per student and TeacherSpace. Existing rows are preserved.
*/
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF COL_LENGTH(N'dbo.TeacherSpaces', N'Description') IS NULL
BEGIN
    ALTER TABLE dbo.TeacherSpaces ADD Description NVARCHAR(2000) NULL;
END;

IF OBJECT_ID(N'dbo.TeacherSpaceRatings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TeacherSpaceRatings
    (
        TeacherSpaceRatingId BIGINT IDENTITY(1,1) NOT NULL
            CONSTRAINT PK_TeacherSpaceRatings PRIMARY KEY,
        TeacherSpaceId BIGINT NOT NULL,
        StudentPersonId BIGINT NOT NULL,
        Rating TINYINT NOT NULL,
        CreatedAt DATETIME2(0) NOT NULL
            CONSTRAINT DF_TeacherSpaceRatings_CreatedAt DEFAULT SYSUTCDATETIME(),
        UpdatedAt DATETIME2(0) NOT NULL
            CONSTRAINT DF_TeacherSpaceRatings_UpdatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT UQ_TeacherSpaceRatings_StudentSpace UNIQUE (TeacherSpaceId, StudentPersonId),
        CONSTRAINT FK_TeacherSpaceRatings_TeacherSpaces FOREIGN KEY (TeacherSpaceId)
            REFERENCES dbo.TeacherSpaces(TeacherSpaceId),
        CONSTRAINT FK_TeacherSpaceRatings_Students FOREIGN KEY (StudentPersonId)
            REFERENCES dbo.StudentProfiles(PersonId),
        CONSTRAINT CK_TeacherSpaceRatings_Rating CHECK (Rating BETWEEN 1 AND 5)
    );
END;

COMMIT TRANSACTION;
GO

SELECT COLUMN_NAME, DATA_TYPE, CHARACTER_MAXIMUM_LENGTH
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_SCHEMA = N'dbo' AND TABLE_NAME = N'TeacherSpaces' AND COLUMN_NAME = N'Description';

SELECT name AS TableName FROM sys.tables
WHERE schema_id = SCHEMA_ID(N'dbo') AND name = N'TeacherSpaceRatings';
