/* Records student video starts so the API can enforce three lifetime starts per video. */
USE [EduHub];
GO

IF OBJECT_ID(N'dbo.VideoPlaybackAttempts', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.VideoPlaybackAttempts
    (
        VideoPlaybackAttemptId BIGINT IDENTITY(1,1) NOT NULL
            CONSTRAINT PK_VideoPlaybackAttempts PRIMARY KEY,
        VideoId BIGINT NOT NULL,
        StudentPersonId BIGINT NOT NULL,
        StartedAt DATETIME2(0) NOT NULL
            CONSTRAINT DF_VideoPlaybackAttempts_StartedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_VideoPlaybackAttempts_Videos FOREIGN KEY (VideoId)
            REFERENCES dbo.Videos(VideoId),
        CONSTRAINT FK_VideoPlaybackAttempts_People FOREIGN KEY (StudentPersonId)
            REFERENCES dbo.People(PersonId)
    );

    CREATE INDEX IX_VideoPlaybackAttempts_VideoStudent
        ON dbo.VideoPlaybackAttempts(VideoId, StudentPersonId);
END;
GO

SELECT OBJECT_NAME(object_id) AS TableName
FROM sys.tables
WHERE name = N'VideoPlaybackAttempts';
GO
