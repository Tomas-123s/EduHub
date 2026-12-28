/*
    EduHub - Add RefreshTokens table
    Run this script in SSMS against the EduHub database.
    Stores SHA-256 hashes of refresh tokens (never raw tokens) to support
    token rotation and revocation alongside short-lived (15-minute) JWT access tokens.
*/
USE EduHub;
GO

IF OBJECT_ID(N'dbo.RefreshTokens', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RefreshTokens
    (
        RefreshTokenId      BIGINT IDENTITY(1, 1) NOT NULL,
        UserAccountId       BIGINT                NOT NULL,
        TokenHash           CHAR(64)              NOT NULL,
        ExpiresAt           DATETIME2(7)          NOT NULL,
        CreatedAt           DATETIME2(7)          NOT NULL
            CONSTRAINT DF_RefreshTokens_CreatedAt DEFAULT (SYSUTCDATETIME()),
        RevokedAt           DATETIME2(7)          NULL,
        ReplacedByTokenHash CHAR(64)              NULL,

        CONSTRAINT PK_RefreshTokens PRIMARY KEY CLUSTERED (RefreshTokenId),
        CONSTRAINT FK_RefreshTokens_UserAccounts
            FOREIGN KEY (UserAccountId) REFERENCES dbo.UserAccounts (UserAccountId),
        CONSTRAINT UQ_RefreshTokens_TokenHash UNIQUE (TokenHash),
        CONSTRAINT CK_RefreshTokens_ExpiresAfterCreated CHECK (ExpiresAt > CreatedAt)
    );

    CREATE NONCLUSTERED INDEX IX_RefreshTokens_UserAccountId_ExpiresAt
        ON dbo.RefreshTokens (UserAccountId, ExpiresAt);
END
GO
