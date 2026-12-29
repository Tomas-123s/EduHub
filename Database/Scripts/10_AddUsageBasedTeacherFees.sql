/*
    Adds the usage-based teacher fee model:
    - prepaid offline coupon batches and one-time coupon codes
    - platform fee snapshots on online course payments
    - one fee per successfully uploaded video
    - monthly video-fee statements and gateway payment attempts
    - optional expiry for coupon-backed TeacherSpace memberships

    Run only after reviewing the physical design. This script does not delete
    teacher plan, subscription, commission, payment, or receipt history.
*/

SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF COL_LENGTH(N'dbo.SpaceMembers', N'AccessExpiresAt') IS NULL
BEGIN
    ALTER TABLE dbo.SpaceMembers
        ADD AccessExpiresAt DATETIME2(0) NULL;
END;

IF OBJECT_ID(N'dbo.PlatformFeeSettings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PlatformFeeSettings
    (
        PlatformFeeSettingsId TINYINT NOT NULL
            CONSTRAINT PK_PlatformFeeSettings PRIMARY KEY,
        OfflineCouponUnitPrice DECIMAL(12,2) NULL,
        OnlineFeeType NVARCHAR(20) NULL,
        OnlineFeeValue DECIMAL(12,2) NULL,
        VideoUploadFee DECIMAL(12,2) NULL,
        UpdatedByPersonId BIGINT NULL,
        UpdatedAt DATETIME2(0) NOT NULL
            CONSTRAINT DF_PlatformFeeSettings_UpdatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT CK_PlatformFeeSettings_Singleton CHECK (PlatformFeeSettingsId = 1),
        CONSTRAINT CK_PlatformFeeSettings_OfflineFee CHECK
            (OfflineCouponUnitPrice IS NULL OR OfflineCouponUnitPrice >= 0),
        CONSTRAINT CK_PlatformFeeSettings_OnlineFee CHECK
            ((OnlineFeeType IS NULL AND OnlineFeeValue IS NULL) OR
             (OnlineFeeType IN (N'Fixed', N'Percentage') AND OnlineFeeValue >= 0 AND
              (OnlineFeeType <> N'Percentage' OR OnlineFeeValue <= 100))),
        CONSTRAINT CK_PlatformFeeSettings_VideoFee CHECK
            (VideoUploadFee IS NULL OR VideoUploadFee >= 0),
        CONSTRAINT FK_PlatformFeeSettings_UpdatedBy FOREIGN KEY (UpdatedByPersonId)
            REFERENCES dbo.People(PersonId)
    );

    INSERT INTO dbo.PlatformFeeSettings (PlatformFeeSettingsId)
    VALUES (1);
END;

IF OBJECT_ID(N'dbo.TeacherPaymentAccounts', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TeacherPaymentAccounts
    (
        TeacherSpaceId BIGINT NOT NULL CONSTRAINT PK_TeacherPaymentAccounts PRIMARY KEY,
        PaymentProvider NVARCHAR(40) NOT NULL,
        MerchantAccountId NVARCHAR(100) NOT NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_TeacherPaymentAccounts_IsActive DEFAULT 1,
        UpdatedByPersonId BIGINT NOT NULL,
        UpdatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_TeacherPaymentAccounts_UpdatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_TeacherPaymentAccounts_TeacherSpaces FOREIGN KEY (TeacherSpaceId)
            REFERENCES dbo.TeacherSpaces(TeacherSpaceId),
        CONSTRAINT FK_TeacherPaymentAccounts_UpdatedBy FOREIGN KEY (UpdatedByPersonId)
            REFERENCES dbo.People(PersonId),
        CONSTRAINT CK_TeacherPaymentAccounts_Provider CHECK (PaymentProvider = N'Paymob')
    );
END;

IF OBJECT_ID(N'dbo.PaymobPaymentOrderLinks', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PaymobPaymentOrderLinks
    (
        PaymobOrderId BIGINT NOT NULL CONSTRAINT PK_PaymobPaymentOrderLinks PRIMARY KEY,
        PaymentType NVARCHAR(30) NOT NULL,
        InternalRecordId BIGINT NOT NULL,
        CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_PaymobPaymentOrderLinks_CreatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT CK_PaymobPaymentOrderLinks_Type CHECK
            (PaymentType IN (N'OfflineCouponBatch', N'CoursePayment', N'UsageStatement'))
    );
    CREATE INDEX IX_PaymobPaymentOrderLinks_Record
        ON dbo.PaymobPaymentOrderLinks(PaymentType, InternalRecordId, CreatedAt DESC);
END;

IF OBJECT_ID(N'dbo.OfflineCouponBatches', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.OfflineCouponBatches
    (
        OfflineCouponBatchId BIGINT IDENTITY(1,1) NOT NULL
            CONSTRAINT PK_OfflineCouponBatches PRIMARY KEY,
        TeacherSpaceId BIGINT NULL,
        TeacherSpaceIdSnapshot BIGINT NOT NULL,
        TeacherSpaceNameSnapshot NVARCHAR(150) NOT NULL,
        TeacherPersonIdSnapshot BIGINT NOT NULL,
        TeacherNameSnapshot NVARCHAR(200) NOT NULL,
        CouponCount INT NOT NULL,
        UnitPriceSnapshot DECIMAL(12,2) NOT NULL,
        TotalAmountSnapshot DECIMAL(12,2) NOT NULL,
        Status NVARCHAR(20) NOT NULL
            CONSTRAINT DF_OfflineCouponBatches_Status DEFAULT N'Pending',
        PaymentProvider NVARCHAR(40) NULL,
        ProviderTransactionId NVARCHAR(150) NULL,
        CreatedAt DATETIME2(0) NOT NULL
            CONSTRAINT DF_OfflineCouponBatches_CreatedAt DEFAULT SYSUTCDATETIME(),
        ConfirmedAt DATETIME2(0) NULL,
        CouponsGeneratedAt DATETIME2(0) NULL,
        CONSTRAINT FK_OfflineCouponBatches_TeacherSpaces FOREIGN KEY (TeacherSpaceId)
            REFERENCES dbo.TeacherSpaces(TeacherSpaceId) ON DELETE SET NULL,
        CONSTRAINT CK_OfflineCouponBatches_Provider CHECK
            ((PaymentProvider IS NULL AND ProviderTransactionId IS NULL) OR
             (PaymentProvider IS NOT NULL AND ProviderTransactionId IS NOT NULL)),
        CONSTRAINT CK_OfflineCouponBatches_Count CHECK (CouponCount > 0),
        CONSTRAINT CK_OfflineCouponBatches_Amounts CHECK
            (UnitPriceSnapshot >= 0 AND TotalAmountSnapshot = CouponCount * UnitPriceSnapshot),
        CONSTRAINT CK_OfflineCouponBatches_Status CHECK
            (Status IN (N'Pending', N'Confirmed', N'Failed', N'Cancelled')),
        CONSTRAINT CK_OfflineCouponBatches_Confirmation CHECK
            ((Status = N'Confirmed' AND ConfirmedAt IS NOT NULL AND CouponsGeneratedAt IS NOT NULL) OR
             (Status <> N'Confirmed' AND ConfirmedAt IS NULL AND CouponsGeneratedAt IS NULL))
    );

    CREATE UNIQUE INDEX UX_OfflineCouponBatches_ProviderTransaction
        ON dbo.OfflineCouponBatches(PaymentProvider, ProviderTransactionId)
        WHERE ProviderTransactionId IS NOT NULL;
    CREATE INDEX IX_OfflineCouponBatches_TeacherSpaceDate
        ON dbo.OfflineCouponBatches(TeacherSpaceIdSnapshot, CreatedAt DESC);
END;

IF OBJECT_ID(N'dbo.OfflineAccessCoupons', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.OfflineAccessCoupons
    (
        OfflineAccessCouponId BIGINT IDENTITY(1,1) NOT NULL
            CONSTRAINT PK_OfflineAccessCoupons PRIMARY KEY,
        OfflineCouponBatchId BIGINT NOT NULL,
        CouponCodeHash BINARY(32) NOT NULL,
        Status NVARCHAR(20) NOT NULL
            CONSTRAINT DF_OfflineAccessCoupons_Status DEFAULT N'Available',
        RedeemedByPersonId BIGINT NULL,
        SpaceMemberId BIGINT NULL,
        RedeemedAt DATETIME2(0) NULL,
        AccessExpiresAt DATETIME2(0) NULL,
        CONSTRAINT FK_OfflineAccessCoupons_Batches FOREIGN KEY (OfflineCouponBatchId)
            REFERENCES dbo.OfflineCouponBatches(OfflineCouponBatchId),
        CONSTRAINT FK_OfflineAccessCoupons_Students FOREIGN KEY (RedeemedByPersonId)
            REFERENCES dbo.StudentProfiles(PersonId),
        CONSTRAINT FK_OfflineAccessCoupons_Members FOREIGN KEY (SpaceMemberId)
            REFERENCES dbo.SpaceMembers(SpaceMemberId),
        CONSTRAINT UQ_OfflineAccessCoupons_CodeHash UNIQUE (CouponCodeHash),
        CONSTRAINT CK_OfflineAccessCoupons_Status CHECK (Status IN (N'Available', N'Redeemed', N'Revoked')),
        CONSTRAINT CK_OfflineAccessCoupons_Redemption CHECK
            ((Status = N'Redeemed' AND RedeemedByPersonId IS NOT NULL AND SpaceMemberId IS NOT NULL AND
              RedeemedAt IS NOT NULL AND AccessExpiresAt IS NOT NULL AND RedeemedAt < AccessExpiresAt) OR
             (Status <> N'Redeemed' AND RedeemedByPersonId IS NULL AND SpaceMemberId IS NULL AND
              RedeemedAt IS NULL AND AccessExpiresAt IS NULL))
    );

    CREATE INDEX IX_OfflineAccessCoupons_BatchStatus
        ON dbo.OfflineAccessCoupons(OfflineCouponBatchId, Status);
    CREATE INDEX IX_OfflineAccessCoupons_StudentExpiry
        ON dbo.OfflineAccessCoupons(RedeemedByPersonId, AccessExpiresAt)
        WHERE RedeemedByPersonId IS NOT NULL;
END;

IF COL_LENGTH(N'dbo.OfflineAccessCoupons', N'CouponCodeCiphertext') IS NULL
BEGIN
    ALTER TABLE dbo.OfflineAccessCoupons ADD CouponCodeCiphertext VARBINARY(MAX) NULL;
END;

IF COL_LENGTH(N'dbo.CoursePayments', N'PlatformFeeTypeSnapshot') IS NULL
    ALTER TABLE dbo.CoursePayments ADD PlatformFeeTypeSnapshot NVARCHAR(20) NULL;
IF COL_LENGTH(N'dbo.CoursePayments', N'PlatformFeeValueSnapshot') IS NULL
    ALTER TABLE dbo.CoursePayments ADD PlatformFeeValueSnapshot DECIMAL(12,2) NULL;
IF COL_LENGTH(N'dbo.CoursePayments', N'PlatformFeeAmountSnapshot') IS NULL
    ALTER TABLE dbo.CoursePayments ADD PlatformFeeAmountSnapshot DECIMAL(12,2) NULL;
IF COL_LENGTH(N'dbo.CoursePayments', N'TeacherAmountSnapshot') IS NULL
    ALTER TABLE dbo.CoursePayments ADD TeacherAmountSnapshot DECIMAL(12,2) NULL;
IF COL_LENGTH(N'dbo.CoursePayments', N'PaymentProvider') IS NULL
    ALTER TABLE dbo.CoursePayments ADD PaymentProvider NVARCHAR(40) NULL;
IF COL_LENGTH(N'dbo.CoursePayments', N'ProviderTransactionId') IS NULL
    ALTER TABLE dbo.CoursePayments ADD ProviderTransactionId NVARCHAR(150) NULL;

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_CoursePayments_Method')
    ALTER TABLE dbo.CoursePayments DROP CONSTRAINT CK_CoursePayments_Method;
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_CoursePayments_Method')
    ALTER TABLE dbo.CoursePayments ADD CONSTRAINT CK_CoursePayments_Method
        CHECK (PaymentMethod IN (N'Gateway', N'Fawry', N'VodafoneCash', N'Cash'));

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_CoursePayments_PlatformFeeSnapshot')
    ALTER TABLE dbo.CoursePayments ADD CONSTRAINT CK_CoursePayments_PlatformFeeSnapshot CHECK
    (
        (PlatformFeeTypeSnapshot IS NULL AND PlatformFeeValueSnapshot IS NULL AND
         PlatformFeeAmountSnapshot IS NULL AND TeacherAmountSnapshot IS NULL) OR
        (PlatformFeeTypeSnapshot IN (N'Fixed', N'Percentage') AND
         PlatformFeeValueSnapshot IS NOT NULL AND PlatformFeeAmountSnapshot IS NOT NULL AND
         TeacherAmountSnapshot IS NOT NULL AND
         PlatformFeeValueSnapshot >= 0 AND PlatformFeeAmountSnapshot >= 0 AND
         TeacherAmountSnapshot >= 0 AND
         PlatformFeeAmountSnapshot + TeacherAmountSnapshot = FinalAmountSnapshot AND
         (PlatformFeeTypeSnapshot <> N'Percentage' OR PlatformFeeValueSnapshot <= 100))
    );

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_CoursePayments_Provider')
    ALTER TABLE dbo.CoursePayments ADD CONSTRAINT CK_CoursePayments_Provider CHECK
    ((PaymentProvider IS NULL AND ProviderTransactionId IS NULL) OR
     (PaymentProvider IS NOT NULL AND ProviderTransactionId IS NOT NULL));

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.CoursePayments')
               AND name = N'UX_CoursePayments_ProviderTransaction')
    CREATE UNIQUE INDEX UX_CoursePayments_ProviderTransaction
        ON dbo.CoursePayments(PaymentProvider, ProviderTransactionId)
        WHERE ProviderTransactionId IS NOT NULL;

IF OBJECT_ID(N'dbo.VideoUsageFees', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.VideoUsageFees
    (
        VideoUsageFeeId BIGINT IDENTITY(1,1) NOT NULL
            CONSTRAINT PK_VideoUsageFees PRIMARY KEY,
        VideoId BIGINT NULL,
        VideoIdSnapshot BIGINT NOT NULL,
        VideoTitleSnapshot NVARCHAR(200) NOT NULL,
        TeacherSpaceId BIGINT NULL,
        TeacherSpaceIdSnapshot BIGINT NOT NULL,
        TeacherPersonIdSnapshot BIGINT NOT NULL,
        TeacherNameSnapshot NVARCHAR(200) NOT NULL,
        FeeAmountSnapshot DECIMAL(12,2) NOT NULL,
        Status NVARCHAR(20) NOT NULL
            CONSTRAINT DF_VideoUsageFees_Status DEFAULT N'Unbilled',
        TeacherUsageStatementId BIGINT NULL,
        CreatedAt DATETIME2(0) NOT NULL
            CONSTRAINT DF_VideoUsageFees_CreatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_VideoUsageFees_Videos FOREIGN KEY (VideoId)
            REFERENCES dbo.Videos(VideoId) ON DELETE SET NULL,
        CONSTRAINT FK_VideoUsageFees_TeacherSpaces FOREIGN KEY (TeacherSpaceId)
            REFERENCES dbo.TeacherSpaces(TeacherSpaceId) ON DELETE SET NULL,
        CONSTRAINT CK_VideoUsageFees_Amount CHECK (FeeAmountSnapshot >= 0),
        CONSTRAINT CK_VideoUsageFees_Status CHECK (Status IN (N'Unbilled', N'Billed', N'Paid', N'Waived'))
    );

    CREATE UNIQUE INDEX UX_VideoUsageFees_Video ON dbo.VideoUsageFees(VideoIdSnapshot);
    CREATE INDEX IX_VideoUsageFees_SpaceStatusDate
        ON dbo.VideoUsageFees(TeacherSpaceIdSnapshot, Status, CreatedAt);
END;

IF OBJECT_ID(N'dbo.TeacherUsageStatements', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TeacherUsageStatements
    (
        TeacherUsageStatementId BIGINT IDENTITY(1,1) NOT NULL
            CONSTRAINT PK_TeacherUsageStatements PRIMARY KEY,
        TeacherSpaceId BIGINT NULL,
        TeacherSpaceIdSnapshot BIGINT NOT NULL,
        TeacherSpaceNameSnapshot NVARCHAR(150) NOT NULL,
        TeacherPersonIdSnapshot BIGINT NOT NULL,
        TeacherNameSnapshot NVARCHAR(200) NOT NULL,
        BillingYear SMALLINT NOT NULL,
        BillingMonth TINYINT NOT NULL,
        TotalVideoFeeAmount DECIMAL(12,2) NOT NULL,
        Status NVARCHAR(20) NOT NULL
            CONSTRAINT DF_TeacherUsageStatements_Status DEFAULT N'Generated',
        GeneratedAt DATETIME2(0) NOT NULL
            CONSTRAINT DF_TeacherUsageStatements_GeneratedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_TeacherUsageStatements_TeacherSpaces FOREIGN KEY (TeacherSpaceId)
            REFERENCES dbo.TeacherSpaces(TeacherSpaceId) ON DELETE SET NULL,
        CONSTRAINT UQ_TeacherUsageStatements_SpacePeriod
            UNIQUE (TeacherSpaceIdSnapshot, BillingYear, BillingMonth),
        CONSTRAINT CK_TeacherUsageStatements_Month CHECK (BillingMonth BETWEEN 1 AND 12),
        CONSTRAINT CK_TeacherUsageStatements_Amount CHECK (TotalVideoFeeAmount >= 0),
        CONSTRAINT CK_TeacherUsageStatements_Status CHECK
            (Status IN (N'Generated', N'PendingPayment', N'Confirmed', N'Cancelled'))
    );

    CREATE INDEX IX_TeacherUsageStatements_PeriodStatus
        ON dbo.TeacherUsageStatements(BillingYear, BillingMonth, Status);
END;

IF COL_LENGTH(N'dbo.VideoUsageFees', N'TeacherUsageStatementId') IS NOT NULL AND
   NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_VideoUsageFees_Statements')
BEGIN
    ALTER TABLE dbo.VideoUsageFees
        ADD CONSTRAINT FK_VideoUsageFees_Statements FOREIGN KEY (TeacherUsageStatementId)
            REFERENCES dbo.TeacherUsageStatements(TeacherUsageStatementId);
END;

IF OBJECT_ID(N'dbo.TeacherUsageStatementPayments', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TeacherUsageStatementPayments
    (
        TeacherUsageStatementPaymentId BIGINT IDENTITY(1,1) NOT NULL
            CONSTRAINT PK_TeacherUsageStatementPayments PRIMARY KEY,
        TeacherUsageStatementId BIGINT NOT NULL,
        AmountSnapshot DECIMAL(12,2) NOT NULL,
        PaymentProvider NVARCHAR(40) NULL,
        ProviderTransactionId NVARCHAR(150) NULL,
        Status NVARCHAR(20) NOT NULL
            CONSTRAINT DF_TeacherUsageStatementPayments_Status DEFAULT N'Pending',
        CreatedAt DATETIME2(0) NOT NULL
            CONSTRAINT DF_TeacherUsageStatementPayments_CreatedAt DEFAULT SYSUTCDATETIME(),
        ConfirmedAt DATETIME2(0) NULL,
        CONSTRAINT FK_TeacherUsageStatementPayments_Statements FOREIGN KEY (TeacherUsageStatementId)
            REFERENCES dbo.TeacherUsageStatements(TeacherUsageStatementId),
        CONSTRAINT CK_TeacherUsageStatementPayments_Amount CHECK (AmountSnapshot >= 0),
        CONSTRAINT CK_TeacherUsageStatementPayments_Status CHECK
            (Status IN (N'Pending', N'Confirmed', N'Failed', N'Cancelled')),
        CONSTRAINT CK_TeacherUsageStatementPayments_Confirmed CHECK
            ((Status = N'Confirmed' AND ConfirmedAt IS NOT NULL) OR
             (Status <> N'Confirmed' AND ConfirmedAt IS NULL)),
        CONSTRAINT CK_TeacherUsageStatementPayments_Provider CHECK
            ((PaymentProvider IS NULL AND ProviderTransactionId IS NULL) OR
             (PaymentProvider IS NOT NULL AND ProviderTransactionId IS NOT NULL))
    );

    CREATE UNIQUE INDEX UX_TeacherUsageStatementPayments_ProviderTransaction
        ON dbo.TeacherUsageStatementPayments(PaymentProvider, ProviderTransactionId)
        WHERE ProviderTransactionId IS NOT NULL;
    CREATE INDEX IX_TeacherUsageStatementPayments_StatementStatus
        ON dbo.TeacherUsageStatementPayments(TeacherUsageStatementId, Status, CreatedAt);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.TeacherUsageStatementPayments')
               AND name = N'UX_TeacherUsageStatementPayments_OnePending')
BEGIN
    CREATE UNIQUE INDEX UX_TeacherUsageStatementPayments_OnePending
        ON dbo.TeacherUsageStatementPayments(TeacherUsageStatementId)
        WHERE Status = N'Pending';
END;

COMMIT TRANSACTION;
GO

/* Verification queries */
SELECT name AS TableName
FROM sys.tables
WHERE name IN
(
    N'PlatformFeeSettings', N'OfflineCouponBatches', N'OfflineAccessCoupons',
    N'VideoUsageFees', N'TeacherUsageStatements', N'TeacherUsageStatementPayments'
)
ORDER BY name;

SELECT COLUMN_NAME, DATA_TYPE, IS_NULLABLE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_SCHEMA = N'dbo' AND TABLE_NAME = N'CoursePayments'
  AND COLUMN_NAME IN
  (
      N'PlatformFeeTypeSnapshot', N'PlatformFeeValueSnapshot', N'PlatformFeeAmountSnapshot',
      N'TeacherAmountSnapshot', N'PaymentProvider', N'ProviderTransactionId'
  )
ORDER BY ORDINAL_POSITION;

SELECT COLUMN_NAME, DATA_TYPE, IS_NULLABLE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_SCHEMA = N'dbo' AND TABLE_NAME = N'SpaceMembers'
  AND COLUMN_NAME = N'AccessExpiresAt';
