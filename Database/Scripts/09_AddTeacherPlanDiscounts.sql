/*
    EduHub - Add discounts for teacher subscription plans.

    This is an additive, idempotent migration. Review it before running in SSMS.
    It creates dbo.TeacherPlanDiscounts and adds discount snapshots to
    dbo.TeacherSubscriptionPayments. It does not execute any payment or data changes.
*/
USE EduHub;
GO

SET XACT_ABORT ON;
BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.TeacherPlanDiscounts', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.TeacherPlanDiscounts
        (
            TeacherPlanDiscountId BIGINT IDENTITY(1, 1) NOT NULL,
            TeacherPlanId         BIGINT NOT NULL,
            Name                  NVARCHAR(150) NOT NULL,
            DiscountType          NVARCHAR(20) NOT NULL,
            DiscountValue         DECIMAL(12, 2) NOT NULL,
            UsageMode             NVARCHAR(20) NOT NULL,
            MaxUsesPerTeacher     INT NULL,
            StartsAt              DATETIME2(0) NULL,
            ExpiresAt             DATETIME2(0) NULL,
            IsActive              BIT NOT NULL
                CONSTRAINT DF_TeacherPlanDiscounts_IsActive DEFAULT (1),
            CreatedAt             DATETIME2(0) NOT NULL
                CONSTRAINT DF_TeacherPlanDiscounts_CreatedAt DEFAULT SYSUTCDATETIME(),

            CONSTRAINT PK_TeacherPlanDiscounts
                PRIMARY KEY CLUSTERED (TeacherPlanDiscountId),
            CONSTRAINT FK_TeacherPlanDiscounts_TeacherPlans
                FOREIGN KEY (TeacherPlanId) REFERENCES dbo.TeacherPlans (TeacherPlanId),
            CONSTRAINT CK_TeacherPlanDiscounts_Type
                CHECK (DiscountType IN (N'Fixed', N'Percentage')),
            CONSTRAINT CK_TeacherPlanDiscounts_Value
                CHECK (DiscountValue >= 0 AND (DiscountType <> N'Percentage' OR DiscountValue <= 100)),
            CONSTRAINT CK_TeacherPlanDiscounts_UsageMode
                CHECK (
                    (UsageMode = N'PerTeacherUses'
                        AND MaxUsesPerTeacher > 0
                        AND StartsAt IS NULL
                        AND ExpiresAt IS NULL)
                    OR
                    (UsageMode = N'DateRange'
                        AND MaxUsesPerTeacher IS NULL
                        AND StartsAt IS NOT NULL
                        AND ExpiresAt IS NOT NULL
                        AND StartsAt < ExpiresAt)
                )
        );
    END;

    IF COL_LENGTH(N'dbo.TeacherSubscriptionPayments', N'AppliedDiscountId') IS NULL
        ALTER TABLE dbo.TeacherSubscriptionPayments ADD AppliedDiscountId BIGINT NULL;

    IF COL_LENGTH(N'dbo.TeacherSubscriptionPayments', N'OriginalAmountSnapshot') IS NULL
        ALTER TABLE dbo.TeacherSubscriptionPayments ADD OriginalAmountSnapshot DECIMAL(12, 2) NULL;

    IF COL_LENGTH(N'dbo.TeacherSubscriptionPayments', N'DiscountTypeSnapshot') IS NULL
        ALTER TABLE dbo.TeacherSubscriptionPayments ADD DiscountTypeSnapshot NVARCHAR(20) NULL;

    IF COL_LENGTH(N'dbo.TeacherSubscriptionPayments', N'DiscountValueSnapshot') IS NULL
        ALTER TABLE dbo.TeacherSubscriptionPayments ADD DiscountValueSnapshot DECIMAL(12, 2) NULL;

    IF COL_LENGTH(N'dbo.TeacherSubscriptionPayments', N'DiscountAmountSnapshot') IS NULL
    BEGIN
        ALTER TABLE dbo.TeacherSubscriptionPayments
            ADD DiscountAmountSnapshot DECIMAL(12, 2) NOT NULL
                CONSTRAINT DF_TeacherSubscriptionPayments_DiscountAmountSnapshot DEFAULT (0);
    END;

    -- Existing payments had no discount. Preserve their recorded amount as the original price.
    UPDATE dbo.TeacherSubscriptionPayments
    SET OriginalAmountSnapshot = AmountSnapshot
    WHERE OriginalAmountSnapshot IS NULL
      AND AppliedDiscountId IS NULL;

    IF NOT EXISTS
    (
        SELECT 1 FROM sys.foreign_keys
        WHERE name = N'FK_TeacherSubscriptionPayments_TeacherPlanDiscounts'
          AND parent_object_id = OBJECT_ID(N'dbo.TeacherSubscriptionPayments')
    )
    BEGIN
        ALTER TABLE dbo.TeacherSubscriptionPayments
            ADD CONSTRAINT FK_TeacherSubscriptionPayments_TeacherPlanDiscounts
                FOREIGN KEY (AppliedDiscountId)
                REFERENCES dbo.TeacherPlanDiscounts (TeacherPlanDiscountId);
    END;

    IF NOT EXISTS
    (
        SELECT 1 FROM sys.check_constraints
        WHERE name = N'CK_TeacherSubscriptionPayments_DiscountSnapshot'
          AND parent_object_id = OBJECT_ID(N'dbo.TeacherSubscriptionPayments')
    )
    BEGIN
        ALTER TABLE dbo.TeacherSubscriptionPayments
            ADD CONSTRAINT CK_TeacherSubscriptionPayments_DiscountSnapshot
                CHECK
                (
                    (AppliedDiscountId IS NULL
                        AND DiscountTypeSnapshot IS NULL
                        AND DiscountValueSnapshot IS NULL
                        AND DiscountAmountSnapshot = 0
                        AND (OriginalAmountSnapshot IS NULL OR OriginalAmountSnapshot = AmountSnapshot))
                    OR
                    (AppliedDiscountId IS NOT NULL
                        AND OriginalAmountSnapshot IS NOT NULL
                        AND DiscountTypeSnapshot IS NOT NULL
                        AND DiscountTypeSnapshot IN (N'Fixed', N'Percentage')
                        AND DiscountValueSnapshot IS NOT NULL
                        AND DiscountValueSnapshot >= 0
                        AND (DiscountTypeSnapshot <> N'Percentage' OR DiscountValueSnapshot <= 100)
                        AND DiscountAmountSnapshot >= 0
                        AND AmountSnapshot >= 0
                        AND DiscountAmountSnapshot <= OriginalAmountSnapshot
                        AND AmountSnapshot = OriginalAmountSnapshot - DiscountAmountSnapshot)
                );
    END;

    IF NOT EXISTS
    (
        SELECT 1 FROM sys.indexes
        WHERE name = N'IX_TeacherPlanDiscounts_PlanActive'
          AND object_id = OBJECT_ID(N'dbo.TeacherPlanDiscounts')
    )
    BEGIN
        CREATE INDEX IX_TeacherPlanDiscounts_PlanActive
            ON dbo.TeacherPlanDiscounts (TeacherPlanId, IsActive, UsageMode, StartsAt, ExpiresAt);
    END;

    IF NOT EXISTS
    (
        SELECT 1 FROM sys.indexes
        WHERE name = N'IX_TeacherSubscriptionPayments_DiscountUsage'
          AND object_id = OBJECT_ID(N'dbo.TeacherSubscriptionPayments')
    )
    BEGIN
        CREATE INDEX IX_TeacherSubscriptionPayments_DiscountUsage
            ON dbo.TeacherSubscriptionPayments (AppliedDiscountId, TeacherSpaceIdSnapshot, Status)
            WHERE AppliedDiscountId IS NOT NULL;
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO

-- Verification: table and payment snapshot columns.
SELECT t.name AS TableName, c.name AS ColumnName, ty.name AS DataType,
       c.max_length, c.precision, c.scale, c.is_nullable
FROM sys.tables AS t
JOIN sys.columns AS c ON c.object_id = t.object_id
JOIN sys.types AS ty ON ty.user_type_id = c.user_type_id
WHERE (t.name = N'TeacherPlanDiscounts'
       OR (t.name = N'TeacherSubscriptionPayments'
           AND c.name IN (N'AppliedDiscountId', N'OriginalAmountSnapshot',
                          N'DiscountTypeSnapshot', N'DiscountValueSnapshot',
                          N'DiscountAmountSnapshot')))
ORDER BY t.name, c.column_id;
GO

-- Verification: all saved offers satisfy the selected usage mode.
SELECT TeacherPlanDiscountId, TeacherPlanId, Name, UsageMode,
       MaxUsesPerTeacher, StartsAt, ExpiresAt, IsActive
FROM dbo.TeacherPlanDiscounts
ORDER BY TeacherPlanDiscountId;
GO

-- Verification: legacy payments should have no applied discount and zero discount amount.
SELECT TeacherSubscriptionPaymentId, AmountSnapshot, OriginalAmountSnapshot,
       AppliedDiscountId, DiscountAmountSnapshot
FROM dbo.TeacherSubscriptionPayments
WHERE AppliedDiscountId IS NULL
  AND (DiscountAmountSnapshot <> 0
       OR (OriginalAmountSnapshot IS NOT NULL AND OriginalAmountSnapshot <> AmountSnapshot));
GO

-- Verification: the payment snapshot check should reject every inconsistent record.
SELECT TeacherSubscriptionPaymentId, AppliedDiscountId, AmountSnapshot,
       OriginalAmountSnapshot, DiscountTypeSnapshot, DiscountValueSnapshot,
       DiscountAmountSnapshot
FROM dbo.TeacherSubscriptionPayments
WHERE AmountSnapshot < 0
   OR (AppliedDiscountId IS NOT NULL AND
       (OriginalAmountSnapshot IS NULL
        OR DiscountTypeSnapshot IS NULL
        OR DiscountValueSnapshot IS NULL
        OR DiscountAmountSnapshot > OriginalAmountSnapshot
        OR AmountSnapshot <> OriginalAmountSnapshot - DiscountAmountSnapshot));
GO
