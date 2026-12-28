/*
    EduHub - Add AccountInvitations table
    Supports one-time invite links for creating Teacher accounts (by PlatformAdmin)
    and Assistant accounts (by a TeacherSpace owner).
    Stores only the SHA-256 hash of the invite token.
*/
USE EduHub;
GO

IF OBJECT_ID(N'dbo.AccountInvitations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AccountInvitations
    (
        AccountInvitationId BIGINT IDENTITY(1, 1) NOT NULL,
        TokenHash           CHAR(64)              NOT NULL,
        AccountType         NVARCHAR(20)          NOT NULL,
        TeacherSpaceId      BIGINT                NULL,
        InvitedByPersonId   BIGINT                NOT NULL,
        ExpiresAt           DATETIME2(7)          NOT NULL,
        UsedAt              DATETIME2(7)          NULL,
        UsedByUserAccountId BIGINT                NULL,
        CreatedAt           DATETIME2(7)          NOT NULL
            CONSTRAINT DF_AccountInvitations_CreatedAt DEFAULT (SYSUTCDATETIME()),

        CONSTRAINT PK_AccountInvitations PRIMARY KEY CLUSTERED (AccountInvitationId),
        CONSTRAINT UQ_AccountInvitations_TokenHash UNIQUE (TokenHash),
        CONSTRAINT FK_AccountInvitations_TeacherSpaces
            FOREIGN KEY (TeacherSpaceId) REFERENCES dbo.TeacherSpaces (TeacherSpaceId),
        CONSTRAINT FK_AccountInvitations_InvitedBy
            FOREIGN KEY (InvitedByPersonId) REFERENCES dbo.People (PersonId),
        CONSTRAINT FK_AccountInvitations_UsedBy
            FOREIGN KEY (UsedByUserAccountId) REFERENCES dbo.UserAccounts (UserAccountId),
        CONSTRAINT CK_AccountInvitations_AccountType
            CHECK (AccountType IN (N'Teacher', N'Assistant')),
        CONSTRAINT CK_AccountInvitations_SpaceScope
            CHECK (
                (AccountType = N'Teacher' AND TeacherSpaceId IS NULL) OR
                (AccountType = N'Assistant' AND TeacherSpaceId IS NOT NULL)
            )
    );

    CREATE NONCLUSTERED INDEX IX_AccountInvitations_ExpiresAt
        ON dbo.AccountInvitations (ExpiresAt);
END
GO
