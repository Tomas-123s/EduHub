-- Adds optional placement columns to dbo.Assessments so teachers can attach
-- an Exam or Assignment to the whole course, a specific section, or a specific lesson.

IF COL_LENGTH('dbo.Assessments', 'CourseSectionId') IS NULL
BEGIN
    ALTER TABLE dbo.Assessments
    ADD CourseSectionId BIGINT NULL;
END;
GO

IF COL_LENGTH('dbo.Assessments', 'LessonId') IS NULL
BEGIN
    ALTER TABLE dbo.Assessments
    ADD LessonId BIGINT NULL;
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.foreign_keys
    WHERE name = 'FK_Assessments_CourseSections'
      AND parent_object_id = OBJECT_ID('dbo.Assessments')
)
BEGIN
    ALTER TABLE dbo.Assessments
    ADD CONSTRAINT FK_Assessments_CourseSections
        FOREIGN KEY (CourseSectionId) REFERENCES dbo.CourseSections(CourseSectionId);
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.foreign_keys
    WHERE name = 'FK_Assessments_Lessons'
      AND parent_object_id = OBJECT_ID('dbo.Assessments')
)
BEGIN
    ALTER TABLE dbo.Assessments
    ADD CONSTRAINT FK_Assessments_Lessons
        FOREIGN KEY (LessonId) REFERENCES dbo.Lessons(LessonId);
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = 'IX_Assessments_CourseSectionId'
      AND object_id = OBJECT_ID('dbo.Assessments')
)
BEGIN
    CREATE INDEX IX_Assessments_CourseSectionId
        ON dbo.Assessments (CourseSectionId)
        WHERE CourseSectionId IS NOT NULL;
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = 'IX_Assessments_LessonId'
      AND object_id = OBJECT_ID('dbo.Assessments')
)
BEGIN
    CREATE INDEX IX_Assessments_LessonId
        ON dbo.Assessments (LessonId)
        WHERE LessonId IS NOT NULL;
END;
GO
