/* Adds one optional compressed cover image to each course. Safe to run again. */
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF COL_LENGTH(N'dbo.Courses', N'CourseImageData') IS NULL
    ALTER TABLE dbo.Courses ADD CourseImageData VARBINARY(MAX) NULL;

IF COL_LENGTH(N'dbo.Courses', N'CourseImageContentType') IS NULL
    ALTER TABLE dbo.Courses ADD CourseImageContentType NVARCHAR(100) NULL;

COMMIT TRANSACTION;
GO

SELECT COLUMN_NAME, DATA_TYPE, CHARACTER_MAXIMUM_LENGTH
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_SCHEMA = N'dbo' AND TABLE_NAME = N'Courses'
  AND COLUMN_NAME IN (N'CourseImageData', N'CourseImageContentType')
ORDER BY COLUMN_NAME;
