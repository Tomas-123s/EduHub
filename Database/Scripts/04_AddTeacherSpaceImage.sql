/*
    EduHub - Add teacher profile image columns to dbo.TeacherSpaces
    Stores compressed JPEG/PNG bytes directly in SQL Server (VARBINARY(MAX)).
*/
USE EduHub;
GO

IF COL_LENGTH(N'dbo.TeacherSpaces', N'TeacherImageData') IS NULL
BEGIN
    ALTER TABLE dbo.TeacherSpaces
        ADD TeacherImageData VARBINARY(MAX) NULL;
END
GO

IF COL_LENGTH(N'dbo.TeacherSpaces', N'TeacherImageContentType') IS NULL
BEGIN
    ALTER TABLE dbo.TeacherSpaces
        ADD TeacherImageContentType NVARCHAR(100) NULL;
END
GO
