/*
    EduHub - Add EmailVerificationCodes table
    Supports 6-digit OTP codes for EmailVerification and PasswordReset.
    Stores SHA-256 hashes only (never raw codes).
*/
USE EduHub;
GO

IF OBJECT_ID(N'dbo.EmailVerificationCodes', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.EmailVerificationCodes
    (
        EmailVerificationCodeId BIGINT IDENTITY(1, 1) NOT NULL,
        UserAccountId           BIGINT                NOT NULL,
        Purpose                 NVARCHAR(30)          NOT NULL,
        CodeHash                CHAR(64)              NOT NULL,
        ExpiresAt               DATETIME2(7)          NOT NULL,
        Attempts                INT                   NOT NULL
            CONSTRAINT DF_EmailVerificationCodes_Attempts DEFAULT (0),
        UsedAt                  DATETIME2(7)          NULL,
        CreatedAt               DATETIME2(7)          NOT NULL
            CONSTRAINT DF_EmailVerificationCodes_CreatedAt DEFAULT (SYSUTCDATETIME()),

        CONSTRAINT PK_EmailVerificationCodes PRIMARY KEY CLUSTERED (EmailVerificationCodeId),
        CONSTRAINT FK_EmailVerificationCodes_UserAccounts
            FOREIGN KEY (UserAccountId) REFERENCES dbo.UserAccounts (UserAccountId),
        CONSTRAINT CK_EmailVerificationCodes_Purpose
            CHECK (Purpose IN (N'EmailVerification', N'PasswordReset')),
        CONSTRAINT CK_EmailVerificationCodes_Attempts
            CHECK (Attempts >= 0)
    );

    CREATE NONCLUSTERED INDEX IX_EmailVerificationCodes_User_Purpose
        ON dbo.EmailVerificationCodes (UserAccountId, Purpose, CreatedAt DESC);
END
GO
