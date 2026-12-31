/*
    EduHub V1 - initial SQL Server schema
    Review this script before running it in SSMS.
    It creates a new EduHub database if one does not exist and then creates
    the schema. It does not drop databases, tables, or existing data.
*/

IF DB_ID(N'EduHub') IS NULL
BEGIN
    CREATE DATABASE [EduHub];
END;
GO

USE [EduHub];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET ARITHABORT ON;
SET NUMERIC_ROUNDABORT OFF;
GO

SET NOCOUNT ON;
GO

/* Identity and authorization */
CREATE TABLE dbo.People
(
    PersonId       BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_People PRIMARY KEY,
    FullName       NVARCHAR(200) NOT NULL,
    Phone          NVARCHAR(32) NOT NULL,
    Email          NVARCHAR(320) NULL,
    CreatedAt      DATETIME2(0) NOT NULL CONSTRAINT DF_People_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt      DATETIME2(0) NOT NULL CONSTRAINT DF_People_UpdatedAt DEFAULT SYSUTCDATETIME()
);
GO

CREATE TABLE dbo.UserAccounts
(
    UserAccountId    BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_UserAccounts PRIMARY KEY,
    PersonId         BIGINT NOT NULL,
    LoginPhone       NVARCHAR(32) NOT NULL,
    NormalizedEmail  NVARCHAR(320) NULL,
    PasswordHash     NVARCHAR(500) NOT NULL,
    AccountType      NVARCHAR(20) NOT NULL,
    AccountStatus    NVARCHAR(20) NOT NULL CONSTRAINT DF_UserAccounts_AccountStatus DEFAULT N'Active',
    CreatedAt        DATETIME2(0) NOT NULL CONSTRAINT DF_UserAccounts_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt        DATETIME2(0) NOT NULL CONSTRAINT DF_UserAccounts_UpdatedAt DEFAULT SYSUTCDATETIME(),
    LastLoginAt      DATETIME2(0) NULL,
    CONSTRAINT UQ_UserAccounts_PersonId UNIQUE (PersonId),
    CONSTRAINT FK_UserAccounts_People FOREIGN KEY (PersonId) REFERENCES dbo.People(PersonId),
    CONSTRAINT CK_UserAccounts_AccountType CHECK (AccountType IN (N'Teacher', N'Student', N'Assistant')),
    CONSTRAINT CK_UserAccounts_AccountStatus CHECK (AccountStatus IN (N'Pending', N'Active', N'Suspended', N'Disabled'))
);
GO

CREATE UNIQUE INDEX UX_UserAccounts_LoginPhone ON dbo.UserAccounts(LoginPhone);
CREATE UNIQUE INDEX UX_UserAccounts_NormalizedEmail ON dbo.UserAccounts(NormalizedEmail) WHERE NormalizedEmail IS NOT NULL;
CREATE INDEX IX_UserAccounts_TypeStatus ON dbo.UserAccounts(AccountType, AccountStatus);
GO

CREATE TABLE dbo.TeacherProfiles
(
    PersonId BIGINT NOT NULL CONSTRAINT PK_TeacherProfiles PRIMARY KEY,
    CONSTRAINT FK_TeacherProfiles_People FOREIGN KEY (PersonId) REFERENCES dbo.People(PersonId)
);

CREATE TABLE dbo.StudentProfiles
(
    PersonId           BIGINT NOT NULL CONSTRAINT PK_StudentProfiles PRIMARY KEY,
    CurrentStudyYearId TINYINT NOT NULL,
    CONSTRAINT FK_StudentProfiles_People FOREIGN KEY (PersonId) REFERENCES dbo.People(PersonId)
);

CREATE TABLE dbo.AssistantProfiles
(
    PersonId BIGINT NOT NULL CONSTRAINT PK_AssistantProfiles PRIMARY KEY,
    CONSTRAINT FK_AssistantProfiles_People FOREIGN KEY (PersonId) REFERENCES dbo.People(PersonId)
);
GO

CREATE TABLE dbo.Roles
(
    RoleId       BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Roles PRIMARY KEY,
    Name         NVARCHAR(100) NOT NULL,
    Scope        NVARCHAR(20) NOT NULL,
    Description  NVARCHAR(500) NULL,
    IsActive     BIT NOT NULL CONSTRAINT DF_Roles_IsActive DEFAULT (1),
    CONSTRAINT CK_Roles_Scope CHECK (Scope IN (N'Global', N'TeacherSpace')),
    CONSTRAINT UQ_Roles_ScopeName UNIQUE (Scope, Name)
);

CREATE TABLE dbo.Permissions
(
    PermissionId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Permissions PRIMARY KEY,
    PermissionKey NVARCHAR(150) NOT NULL,
    Scope         NVARCHAR(20) NOT NULL,
    Description   NVARCHAR(500) NULL,
    CONSTRAINT UQ_Permissions_Key UNIQUE (PermissionKey),
    CONSTRAINT CK_Permissions_Scope CHECK (Scope IN (N'Global', N'TeacherSpace'))
);

CREATE TABLE dbo.RolePermissions
(
    RoleId       BIGINT NOT NULL,
    PermissionId BIGINT NOT NULL,
    CONSTRAINT PK_RolePermissions PRIMARY KEY (RoleId, PermissionId),
    CONSTRAINT FK_RolePermissions_Roles FOREIGN KEY (RoleId) REFERENCES dbo.Roles(RoleId),
    CONSTRAINT FK_RolePermissions_Permissions FOREIGN KEY (PermissionId) REFERENCES dbo.Permissions(PermissionId)
);

CREATE TABLE dbo.UserRoles
(
    UserRoleId         BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_UserRoles PRIMARY KEY,
    UserAccountId      BIGINT NOT NULL,
    RoleId             BIGINT NOT NULL,
    AssignedAt         DATETIME2(0) NOT NULL CONSTRAINT DF_UserRoles_AssignedAt DEFAULT SYSUTCDATETIME(),
    AssignedByPersonId BIGINT NULL,
    CONSTRAINT UQ_UserRoles_UserRole UNIQUE (UserAccountId, RoleId),
    CONSTRAINT FK_UserRoles_UserAccounts FOREIGN KEY (UserAccountId) REFERENCES dbo.UserAccounts(UserAccountId),
    CONSTRAINT FK_UserRoles_Roles FOREIGN KEY (RoleId) REFERENCES dbo.Roles(RoleId),
    CONSTRAINT FK_UserRoles_AssignedBy FOREIGN KEY (AssignedByPersonId) REFERENCES dbo.People(PersonId)
);
GO

/* TeacherSpaces and membership */
CREATE TABLE dbo.TeacherSpaces
(
    TeacherSpaceId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TeacherSpaces PRIMARY KEY,
    OwnerPersonId  BIGINT NOT NULL,
    Name           NVARCHAR(200) NOT NULL,
    Status         NVARCHAR(20) NOT NULL CONSTRAINT DF_TeacherSpaces_Status DEFAULT N'Active',
    CreatedAt      DATETIME2(0) NOT NULL CONSTRAINT DF_TeacherSpaces_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt      DATETIME2(0) NOT NULL CONSTRAINT DF_TeacherSpaces_UpdatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT UQ_TeacherSpaces_Owner UNIQUE (OwnerPersonId),
    CONSTRAINT FK_TeacherSpaces_TeacherProfiles FOREIGN KEY (OwnerPersonId) REFERENCES dbo.TeacherProfiles(PersonId),
    CONSTRAINT CK_TeacherSpaces_Status CHECK (Status IN (N'Active', N'Inactive', N'Suspended', N'Deleted'))
);
GO

CREATE TABLE dbo.SpaceMembers
(
    SpaceMemberId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SpaceMembers PRIMARY KEY,
    TeacherSpaceId BIGINT NOT NULL,
    PersonId       BIGINT NOT NULL,
    RoleId         BIGINT NOT NULL,
    Status         NVARCHAR(20) NOT NULL CONSTRAINT DF_SpaceMembers_Status DEFAULT N'Active',
    JoinedAt       DATETIME2(0) NOT NULL CONSTRAINT DF_SpaceMembers_JoinedAt DEFAULT SYSUTCDATETIME(),
    EndedAt        DATETIME2(0) NULL,
    CONSTRAINT FK_SpaceMembers_TeacherSpaces FOREIGN KEY (TeacherSpaceId) REFERENCES dbo.TeacherSpaces(TeacherSpaceId),
    CONSTRAINT FK_SpaceMembers_People FOREIGN KEY (PersonId) REFERENCES dbo.People(PersonId),
    CONSTRAINT FK_SpaceMembers_Roles FOREIGN KEY (RoleId) REFERENCES dbo.Roles(RoleId),
    CONSTRAINT CK_SpaceMembers_Status CHECK (Status IN (N'Active', N'Ended', N'Removed')),
    CONSTRAINT CK_SpaceMembers_EndDate CHECK ((Status = N'Active' AND EndedAt IS NULL) OR (Status <> N'Active' AND EndedAt IS NOT NULL))
);
GO

CREATE UNIQUE INDEX UX_SpaceMembers_OneActiveMembership
    ON dbo.SpaceMembers(TeacherSpaceId, PersonId) WHERE Status = N'Active';
CREATE INDEX IX_SpaceMembers_PersonStatus ON dbo.SpaceMembers(PersonId, Status);
CREATE INDEX IX_SpaceMembers_SpaceStatus ON dbo.SpaceMembers(TeacherSpaceId, Status);
GO

CREATE TABLE dbo.SpaceMemberPermissions
(
    SpaceMemberPermissionId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SpaceMemberPermissions PRIMARY KEY,
    SpaceMemberId           BIGINT NOT NULL,
    PermissionId            BIGINT NOT NULL,
    Effect                  NVARCHAR(10) NOT NULL,
    AssignedByPersonId      BIGINT NOT NULL,
    AssignedAt              DATETIME2(0) NOT NULL CONSTRAINT DF_SpaceMemberPermissions_AssignedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt               DATETIME2(0) NOT NULL CONSTRAINT DF_SpaceMemberPermissions_UpdatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT UQ_SpaceMemberPermissions_MemberPermission UNIQUE (SpaceMemberId, PermissionId),
    CONSTRAINT FK_SpaceMemberPermissions_Members FOREIGN KEY (SpaceMemberId) REFERENCES dbo.SpaceMembers(SpaceMemberId),
    CONSTRAINT FK_SpaceMemberPermissions_Permissions FOREIGN KEY (PermissionId) REFERENCES dbo.Permissions(PermissionId),
    CONSTRAINT FK_SpaceMemberPermissions_AssignedBy FOREIGN KEY (AssignedByPersonId) REFERENCES dbo.People(PersonId),
    CONSTRAINT CK_SpaceMemberPermissions_Effect CHECK (Effect IN (N'Allow', N'Deny'))
);
GO

/* Academic system */
CREATE TABLE dbo.StudyYears
(
    StudyYearId TINYINT NOT NULL CONSTRAINT PK_StudyYears PRIMARY KEY,
    Name        NVARCHAR(50) NOT NULL,
    Stage       NVARCHAR(20) NOT NULL,
    SequenceNo  TINYINT NOT NULL,
    NextStudyYearId TINYINT NULL,
    CONSTRAINT UQ_StudyYears_Name UNIQUE (Name),
    CONSTRAINT UQ_StudyYears_Sequence UNIQUE (SequenceNo),
    CONSTRAINT FK_StudyYears_Next FOREIGN KEY (NextStudyYearId) REFERENCES dbo.StudyYears(StudyYearId),
    CONSTRAINT CK_StudyYears_Stage CHECK (Stage IN (N'Primary', N'Preparatory', N'Secondary')),
    CONSTRAINT CK_StudyYears_Range CHECK (StudyYearId BETWEEN 1 AND 12 AND SequenceNo BETWEEN 1 AND 12)
);

ALTER TABLE dbo.StudentProfiles
    ADD CONSTRAINT FK_StudentProfiles_StudyYears FOREIGN KEY (CurrentStudyYearId) REFERENCES dbo.StudyYears(StudyYearId);
GO

CREATE TABLE dbo.AcademicYears
(
    AcademicYearId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AcademicYears PRIMARY KEY,
    Name           NVARCHAR(50) NOT NULL,
    StartDate      DATE NOT NULL,
    EndDate        DATE NOT NULL,
    PreservationGracePeriodDays SMALLINT NOT NULL CONSTRAINT DF_AcademicYears_GraceDays DEFAULT (30),
    PreservationPrice DECIMAL(12,2) NULL,
    IsPreservationActive BIT NOT NULL CONSTRAINT DF_AcademicYears_PreservationActive DEFAULT (0),
    IsActive       BIT NOT NULL CONSTRAINT DF_AcademicYears_IsActive DEFAULT (0),
    CONSTRAINT UQ_AcademicYears_Name UNIQUE (Name),
    CONSTRAINT CK_AcademicYears_Dates CHECK (StartDate < EndDate),
    CONSTRAINT CK_AcademicYears_Grace CHECK (PreservationGracePeriodDays >= 0),
    CONSTRAINT CK_AcademicYears_PreservationPrice CHECK ((PreservationPrice IS NULL OR PreservationPrice >= 0) AND (IsPreservationActive = 0 OR PreservationPrice IS NOT NULL))
);

CREATE TABLE dbo.StudentStudyYearHistory
(
    StudentStudyYearHistoryId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_StudentStudyYearHistory PRIMARY KEY,
    StudentPersonId BIGINT NOT NULL,
    AcademicYearId  BIGINT NOT NULL,
    FromStudyYearId TINYINT NULL,
    ToStudyYearId   TINYINT NULL,
    QualifyingPreservationRecordId BIGINT NOT NULL,
    ChangedAt       DATETIME2(0) NOT NULL CONSTRAINT DF_StudentStudyYearHistory_ChangedAt DEFAULT SYSUTCDATETIME(),
    ChangeReason    NVARCHAR(200) NOT NULL,
    CONSTRAINT UQ_StudentStudyYearHistory_StudentYear UNIQUE (StudentPersonId, AcademicYearId),
    CONSTRAINT FK_StudentStudyYearHistory_Students FOREIGN KEY (StudentPersonId) REFERENCES dbo.StudentProfiles(PersonId),
    CONSTRAINT FK_StudentStudyYearHistory_AcademicYears FOREIGN KEY (AcademicYearId) REFERENCES dbo.AcademicYears(AcademicYearId),
    CONSTRAINT FK_StudentStudyYearHistory_FromYear FOREIGN KEY (FromStudyYearId) REFERENCES dbo.StudyYears(StudyYearId),
    CONSTRAINT FK_StudentStudyYearHistory_ToYear FOREIGN KEY (ToStudyYearId) REFERENCES dbo.StudyYears(StudyYearId),
    CONSTRAINT CK_StudentStudyYearHistory_Transition CHECK (FromStudyYearId IS NOT NULL OR ToStudyYearId IS NOT NULL)
);
GO

/* Plans and subscriptions */
CREATE TABLE dbo.TeacherPlans
(
    TeacherPlanId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TeacherPlans PRIMARY KEY,
    Name          NVARCHAR(100) NOT NULL,
    Price         DECIMAL(12,2) NOT NULL,
    DurationDays  SMALLINT NOT NULL,
    MaxStudents   INT NULL,
    MaxVideos     INT NULL,
    MaxStorageGB  DECIMAL(12,2) NULL,
    MaxCourses    INT NULL,
    IsActive      BIT NOT NULL CONSTRAINT DF_TeacherPlans_IsActive DEFAULT (1),
    CreatedAt     DATETIME2(0) NOT NULL CONSTRAINT DF_TeacherPlans_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT CK_TeacherPlans_Price CHECK (Price >= 0),
    CONSTRAINT CK_TeacherPlans_Duration CHECK (DurationDays > 0),
    CONSTRAINT CK_TeacherPlans_Limits CHECK ((MaxStudents IS NULL OR MaxStudents >= 0) AND (MaxVideos IS NULL OR MaxVideos >= 0) AND (MaxStorageGB IS NULL OR MaxStorageGB >= 0) AND (MaxCourses IS NULL OR MaxCourses >= 0))
);

CREATE TABLE dbo.TeacherSubscriptions
(
    TeacherSubscriptionId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TeacherSubscriptions PRIMARY KEY,
    TeacherSpaceId BIGINT NOT NULL,
    TeacherPlanId  BIGINT NOT NULL,
    StartedAt      DATETIME2(0) NOT NULL,
    ExpiresAt      DATETIME2(0) NOT NULL,
    Status         NVARCHAR(20) NOT NULL,
    CreatedAt      DATETIME2(0) NOT NULL CONSTRAINT DF_TeacherSubscriptions_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_TeacherSubscriptions_Spaces FOREIGN KEY (TeacherSpaceId) REFERENCES dbo.TeacherSpaces(TeacherSpaceId),
    CONSTRAINT FK_TeacherSubscriptions_Plans FOREIGN KEY (TeacherPlanId) REFERENCES dbo.TeacherPlans(TeacherPlanId),
    CONSTRAINT CK_TeacherSubscriptions_Status CHECK (Status IN (N'Pending', N'Active', N'Expired', N'Cancelled')),
    CONSTRAINT CK_TeacherSubscriptions_Dates CHECK (StartedAt < ExpiresAt)
);
GO

CREATE INDEX IX_TeacherSubscriptions_ExpiryStatus ON dbo.TeacherSubscriptions(Status, ExpiresAt);
CREATE INDEX IX_TeacherSubscriptions_SpaceStatus ON dbo.TeacherSubscriptions(TeacherSpaceId, Status);
CREATE UNIQUE INDEX UX_TeacherSubscriptions_OneActivePerSpace ON dbo.TeacherSubscriptions(TeacherSpaceId) WHERE Status = N'Active';
GO

CREATE TABLE dbo.TeacherQuotaOverrides
(
    TeacherQuotaOverrideId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TeacherQuotaOverrides PRIMARY KEY,
    TeacherSpaceId BIGINT NOT NULL,
    LimitType      NVARCHAR(20) NOT NULL,
    OverrideMode   NVARCHAR(20) NOT NULL,
    OverrideValue  DECIMAL(12,2) NULL,
    ChangedByPersonId BIGINT NOT NULL,
    ChangedAt      DATETIME2(0) NOT NULL CONSTRAINT DF_TeacherQuotaOverrides_ChangedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT UQ_TeacherQuotaOverrides_SpaceLimit UNIQUE (TeacherSpaceId, LimitType),
    CONSTRAINT FK_TeacherQuotaOverrides_Spaces FOREIGN KEY (TeacherSpaceId) REFERENCES dbo.TeacherSpaces(TeacherSpaceId),
    CONSTRAINT FK_TeacherQuotaOverrides_ChangedBy FOREIGN KEY (ChangedByPersonId) REFERENCES dbo.People(PersonId),
    CONSTRAINT CK_TeacherQuotaOverrides_LimitType CHECK (LimitType IN (N'Students', N'Videos', N'StorageGB', N'Courses')),
    CONSTRAINT CK_TeacherQuotaOverrides_Mode CHECK (OverrideMode IN (N'Inherit', N'Limit', N'Unlimited')),
    CONSTRAINT CK_TeacherQuotaOverrides_Value CHECK ((OverrideMode = N'Limit' AND OverrideValue IS NOT NULL AND OverrideValue >= 0 AND (LimitType = N'StorageGB' OR OverrideValue = FLOOR(OverrideValue))) OR (OverrideMode IN (N'Inherit', N'Unlimited') AND OverrideValue IS NULL))
);

CREATE TABLE dbo.TeacherSubscriptionPayments
(
    TeacherSubscriptionPaymentId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TeacherSubscriptionPayments PRIMARY KEY,
    TeacherSubscriptionId BIGINT NULL,
    SubscriptionIdSnapshot BIGINT NOT NULL,
    TeacherSpaceIdSnapshot BIGINT NOT NULL,
    TeacherPersonIdSnapshot BIGINT NOT NULL,
    TeacherNameSnapshot NVARCHAR(200) NOT NULL,
    TeacherPhoneSnapshot NVARCHAR(32) NOT NULL,
    PlanNameSnapshot NVARCHAR(100) NOT NULL,
    AmountSnapshot DECIMAL(12,2) NOT NULL,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_TeacherSubscriptionPayments_Status DEFAULT N'Pending',
    CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_TeacherSubscriptionPayments_CreatedAt DEFAULT SYSUTCDATETIME(),
    ConfirmedAt DATETIME2(0) NULL,
    CONSTRAINT FK_TeacherSubscriptionPayments_Subscriptions FOREIGN KEY (TeacherSubscriptionId) REFERENCES dbo.TeacherSubscriptions(TeacherSubscriptionId) ON DELETE SET NULL,
    CONSTRAINT CK_TeacherSubscriptionPayments_Amount CHECK (AmountSnapshot >= 0),
    CONSTRAINT CK_TeacherSubscriptionPayments_Status CHECK (Status IN (N'Pending', N'Confirmed', N'Cancelled')),
    CONSTRAINT CK_TeacherSubscriptionPayments_Confirmed CHECK ((Status = N'Confirmed' AND ConfirmedAt IS NOT NULL) OR (Status <> N'Confirmed' AND ConfirmedAt IS NULL))
);

CREATE TABLE dbo.TeacherSubscriptionPaymentReceipts
(
    TeacherSubscriptionPaymentReceiptId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TeacherSubscriptionPaymentReceipts PRIMARY KEY,
    TeacherSubscriptionPaymentId BIGINT NOT NULL,
    ImageData VARBINARY(MAX) NULL,
    ImageContentType NVARCHAR(100) NOT NULL,
    OriginalFileName NVARCHAR(255) NOT NULL,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_TeacherSubscriptionPaymentReceipts_Status DEFAULT N'Pending',
    SubmittedAt DATETIME2(0) NOT NULL CONSTRAINT DF_TeacherSubscriptionPaymentReceipts_SubmittedAt DEFAULT SYSUTCDATETIME(),
    ReviewedByPersonId BIGINT NULL,
    ReviewerNameSnapshot NVARCHAR(200) NULL,
    ReviewedAt DATETIME2(0) NULL,
    ReviewNotes NVARCHAR(1000) NULL,
    ImageDeleteAfter DATETIME2(0) NULL,
    ImageDeletedAt DATETIME2(0) NULL,
    CONSTRAINT FK_TeacherSubscriptionPaymentReceipts_Payments FOREIGN KEY (TeacherSubscriptionPaymentId) REFERENCES dbo.TeacherSubscriptionPayments(TeacherSubscriptionPaymentId),
    CONSTRAINT FK_TeacherSubscriptionPaymentReceipts_Reviewer FOREIGN KEY (ReviewedByPersonId) REFERENCES dbo.People(PersonId) ON DELETE SET NULL,
    CONSTRAINT CK_TeacherSubscriptionPaymentReceipts_Status CHECK (Status IN (N'Pending', N'Accepted', N'Rejected')),
    CONSTRAINT CK_TeacherSubscriptionPaymentReceipts_Image CHECK ((Status = N'Pending' AND ImageData IS NOT NULL) OR Status <> N'Pending'),
    CONSTRAINT CK_TeacherSubscriptionPaymentReceipts_Deleted CHECK (ImageDeletedAt IS NULL OR (ImageData IS NULL AND ImageDeleteAfter IS NOT NULL AND ImageDeletedAt >= ImageDeleteAfter)),
    CONSTRAINT CK_TeacherSubscriptionPaymentReceipts_ReviewState CHECK ((Status = N'Pending' AND ReviewedAt IS NULL AND ReviewerNameSnapshot IS NULL AND ImageDeleteAfter IS NULL) OR (Status IN (N'Accepted', N'Rejected') AND ReviewedAt IS NOT NULL AND ReviewerNameSnapshot IS NOT NULL AND ImageDeleteAfter IS NOT NULL AND ImageDeleteAfter = DATEADD(DAY, 7, ReviewedAt)))
);
GO

CREATE UNIQUE INDEX UX_TeacherSubscriptionPaymentReceipts_OnePending
    ON dbo.TeacherSubscriptionPaymentReceipts(TeacherSubscriptionPaymentId) WHERE Status = N'Pending';
CREATE INDEX IX_TeacherSubscriptionPaymentReceipts_Review ON dbo.TeacherSubscriptionPaymentReceipts(Status, SubmittedAt);
GO

/* Courses, content, discounts, enrollments, and course payments */
CREATE TABLE dbo.Courses
(
    CourseId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Courses PRIMARY KEY,
    TeacherSpaceId BIGINT NOT NULL,
    Title NVARCHAR(200) NOT NULL,
    Description NVARCHAR(MAX) NULL,
    OriginalPrice DECIMAL(12,2) NOT NULL,
    IsPublished BIT NOT NULL CONSTRAINT DF_Courses_IsPublished DEFAULT (0),
    CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Courses_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Courses_UpdatedAt DEFAULT SYSUTCDATETIME(),
    IsDeleted BIT NOT NULL CONSTRAINT DF_Courses_IsDeleted DEFAULT (0),
    DeletedAt DATETIME2(0) NULL,
    CONSTRAINT FK_Courses_TeacherSpaces FOREIGN KEY (TeacherSpaceId) REFERENCES dbo.TeacherSpaces(TeacherSpaceId),
    CONSTRAINT CK_Courses_Price CHECK (OriginalPrice >= 0),
    CONSTRAINT CK_Courses_DeleteState CHECK ((IsDeleted = 0 AND DeletedAt IS NULL) OR (IsDeleted = 1 AND DeletedAt IS NOT NULL))
);

CREATE TABLE dbo.CourseStudyYears
(
    CourseId BIGINT NOT NULL,
    StudyYearId TINYINT NOT NULL,
    CONSTRAINT PK_CourseStudyYears PRIMARY KEY (CourseId, StudyYearId),
    CONSTRAINT FK_CourseStudyYears_Courses FOREIGN KEY (CourseId) REFERENCES dbo.Courses(CourseId),
    CONSTRAINT FK_CourseStudyYears_StudyYears FOREIGN KEY (StudyYearId) REFERENCES dbo.StudyYears(StudyYearId)
);

CREATE TABLE dbo.CourseSections
(
    CourseSectionId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CourseSections PRIMARY KEY,
    CourseId BIGINT NOT NULL,
    Title NVARCHAR(200) NOT NULL,
    Description NVARCHAR(MAX) NULL,
    SortOrder INT NOT NULL,
    CONSTRAINT FK_CourseSections_Courses FOREIGN KEY (CourseId) REFERENCES dbo.Courses(CourseId),
    CONSTRAINT CK_CourseSections_SortOrder CHECK (SortOrder >= 0),
    CONSTRAINT UQ_CourseSections_Order UNIQUE (CourseId, SortOrder)
);

CREATE TABLE dbo.Lessons
(
    LessonId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Lessons PRIMARY KEY,
    CourseSectionId BIGINT NOT NULL,
    Title NVARCHAR(200) NOT NULL,
    Description NVARCHAR(MAX) NULL,
    SortOrder INT NOT NULL,
    IsPublished BIT NOT NULL CONSTRAINT DF_Lessons_IsPublished DEFAULT (0),
    AvailableAt DATETIME2(0) NULL,
    CONSTRAINT FK_Lessons_CourseSections FOREIGN KEY (CourseSectionId) REFERENCES dbo.CourseSections(CourseSectionId),
    CONSTRAINT CK_Lessons_SortOrder CHECK (SortOrder >= 0),
    CONSTRAINT UQ_Lessons_Order UNIQUE (CourseSectionId, SortOrder)
);

CREATE TABLE dbo.Videos
(
    VideoId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Videos PRIMARY KEY,
    LessonId BIGINT NOT NULL,
    ProviderVideoId NVARCHAR(150) NULL,
    Title NVARCHAR(200) NOT NULL,
    ProcessingStatus NVARCHAR(20) NOT NULL CONSTRAINT DF_Videos_Status DEFAULT N'Pending',
    ProviderStorageGB DECIMAL(12,3) NULL,
    CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Videos_CreatedAt DEFAULT SYSUTCDATETIME(),
    DeleteRequestedAt DATETIME2(0) NULL,
    DeleteAttemptCount INT NOT NULL CONSTRAINT DF_Videos_DeleteAttemptCount DEFAULT (0),
    LastDeleteAttemptAt DATETIME2(0) NULL,
    LastDeleteError NVARCHAR(1000) NULL,
    DeletedAt DATETIME2(0) NULL,
    CONSTRAINT FK_Videos_Lessons FOREIGN KEY (LessonId) REFERENCES dbo.Lessons(LessonId),
    CONSTRAINT CK_Videos_Status CHECK (ProcessingStatus IN (N'Pending', N'Processing', N'Ready', N'Failed', N'DeletePending', N'Deleted')),
    CONSTRAINT CK_Videos_Storage CHECK (ProviderStorageGB IS NULL OR ProviderStorageGB >= 0),
    CONSTRAINT CK_Videos_DeleteCount CHECK (DeleteAttemptCount >= 0)
);
GO

CREATE UNIQUE INDEX UX_Videos_ProviderVideoId ON dbo.Videos(ProviderVideoId) WHERE ProviderVideoId IS NOT NULL;
CREATE INDEX IX_Videos_Status ON dbo.Videos(ProcessingStatus, CreatedAt);
CREATE INDEX IX_Videos_DeleteRetry ON dbo.Videos(ProcessingStatus, LastDeleteAttemptAt) WHERE ProcessingStatus = N'DeletePending';
CREATE INDEX IX_Courses_SpaceActive ON dbo.Courses(TeacherSpaceId, IsDeleted);
CREATE INDEX IX_CourseSections_CourseOrder ON dbo.CourseSections(CourseId, SortOrder);
CREATE INDEX IX_Lessons_SectionOrder ON dbo.Lessons(CourseSectionId, SortOrder);
CREATE INDEX IX_CourseStudyYears_StudyYear ON dbo.CourseStudyYears(StudyYearId, CourseId);
GO

CREATE TABLE dbo.Discounts
(
    DiscountId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Discounts PRIMARY KEY,
    TeacherSpaceId BIGINT NOT NULL,
    Name NVARCHAR(150) NOT NULL,
    DiscountType NVARCHAR(20) NOT NULL,
    DiscountValue DECIMAL(12,2) NOT NULL,
    StartsAt DATETIME2(0) NOT NULL,
    ExpiresAt DATETIME2(0) NULL,
    IsActive BIT NOT NULL CONSTRAINT DF_Discounts_IsActive DEFAULT (1),
    CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Discounts_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_Discounts_TeacherSpaces FOREIGN KEY (TeacherSpaceId) REFERENCES dbo.TeacherSpaces(TeacherSpaceId),
    CONSTRAINT CK_Discounts_Type CHECK (DiscountType IN (N'Fixed', N'Percentage')),
    CONSTRAINT CK_Discounts_Value CHECK (DiscountValue >= 0 AND (DiscountType <> N'Percentage' OR DiscountValue <= 100)),
    CONSTRAINT CK_Discounts_Dates CHECK (ExpiresAt IS NULL OR StartsAt < ExpiresAt)
);

CREATE TABLE dbo.DiscountCourses
(
    DiscountId BIGINT NOT NULL,
    CourseId BIGINT NOT NULL,
    CONSTRAINT PK_DiscountCourses PRIMARY KEY (DiscountId, CourseId),
    CONSTRAINT FK_DiscountCourses_Discounts FOREIGN KEY (DiscountId) REFERENCES dbo.Discounts(DiscountId),
    CONSTRAINT FK_DiscountCourses_Courses FOREIGN KEY (CourseId) REFERENCES dbo.Courses(CourseId)
);
GO

CREATE INDEX IX_Discounts_SpaceActiveDates ON dbo.Discounts(TeacherSpaceId, IsActive, StartsAt, ExpiresAt);
CREATE INDEX IX_DiscountCourses_Course ON dbo.DiscountCourses(CourseId, DiscountId);
GO

CREATE TABLE dbo.CourseEnrollments
(
    CourseEnrollmentId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CourseEnrollments PRIMARY KEY,
    CourseId BIGINT NOT NULL,
    SpaceMemberId BIGINT NOT NULL,
    Mode NVARCHAR(10) NOT NULL,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_CourseEnrollments_Status DEFAULT N'Pending',
    EnrolledAt DATETIME2(0) NOT NULL CONSTRAINT DF_CourseEnrollments_EnrolledAt DEFAULT SYSUTCDATETIME(),
    EndedAt DATETIME2(0) NULL,
    CONSTRAINT FK_CourseEnrollments_Courses FOREIGN KEY (CourseId) REFERENCES dbo.Courses(CourseId),
    CONSTRAINT FK_CourseEnrollments_SpaceMembers FOREIGN KEY (SpaceMemberId) REFERENCES dbo.SpaceMembers(SpaceMemberId),
    CONSTRAINT CK_CourseEnrollments_Mode CHECK (Mode IN (N'Online', N'Offline')),
    CONSTRAINT CK_CourseEnrollments_Status CHECK (Status IN (N'Pending', N'Active', N'Cancelled', N'Completed')),
    CONSTRAINT CK_CourseEnrollments_EndDate CHECK ((Status IN (N'Pending', N'Active') AND EndedAt IS NULL) OR (Status IN (N'Cancelled', N'Completed') AND EndedAt IS NOT NULL))
);
GO

CREATE UNIQUE INDEX UX_CourseEnrollments_OneActive
    ON dbo.CourseEnrollments(CourseId, SpaceMemberId) WHERE Status = N'Active';
CREATE INDEX IX_CourseEnrollments_CourseDate ON dbo.CourseEnrollments(CourseId, EnrolledAt);
CREATE INDEX IX_CourseEnrollments_MemberStatus ON dbo.CourseEnrollments(SpaceMemberId, Status);
GO

CREATE TABLE dbo.CoursePayments
(
    CoursePaymentId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CoursePayments PRIMARY KEY,
    CourseEnrollmentId BIGINT NULL,
    CourseEnrollmentIdSnapshot BIGINT NOT NULL,
    CourseIdSnapshot BIGINT NOT NULL,
    CourseTitleSnapshot NVARCHAR(200) NOT NULL,
    TeacherSpaceIdSnapshot BIGINT NOT NULL,
    TeacherPersonIdSnapshot BIGINT NOT NULL,
    TeacherNameSnapshot NVARCHAR(200) NOT NULL,
    TeacherPhoneSnapshot NVARCHAR(32) NOT NULL,
    StudentPersonId BIGINT NULL,
    StudentPersonIdSnapshot BIGINT NOT NULL,
    StudentNameSnapshot NVARCHAR(200) NOT NULL,
    StudentPhoneSnapshot NVARCHAR(32) NOT NULL,
    OriginalPriceSnapshot DECIMAL(12,2) NOT NULL,
    AppliedDiscountId BIGINT NULL,
    DiscountTypeSnapshot NVARCHAR(20) NULL,
    DiscountValueSnapshot DECIMAL(12,2) NULL,
    DiscountAmountSnapshot DECIMAL(12,2) NOT NULL,
    FinalAmountSnapshot DECIMAL(12,2) NOT NULL,
    PaymentMethod NVARCHAR(20) NOT NULL,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_CoursePayments_Status DEFAULT N'Pending',
    CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_CoursePayments_CreatedAt DEFAULT SYSUTCDATETIME(),
    ConfirmedAt DATETIME2(0) NULL,
    ReviewedByPersonId BIGINT NULL,
    ReviewerNameSnapshot NVARCHAR(200) NULL,
    ReviewNotes NVARCHAR(1000) NULL,
    CONSTRAINT FK_CoursePayments_Enrollments FOREIGN KEY (CourseEnrollmentId) REFERENCES dbo.CourseEnrollments(CourseEnrollmentId) ON DELETE SET NULL,
    CONSTRAINT FK_CoursePayments_Students FOREIGN KEY (StudentPersonId) REFERENCES dbo.StudentProfiles(PersonId) ON DELETE SET NULL,
    CONSTRAINT FK_CoursePayments_Discounts FOREIGN KEY (AppliedDiscountId) REFERENCES dbo.Discounts(DiscountId) ON DELETE SET NULL,
    CONSTRAINT FK_CoursePayments_Reviewer FOREIGN KEY (ReviewedByPersonId) REFERENCES dbo.People(PersonId) ON DELETE SET NULL,
    CONSTRAINT CK_CoursePayments_Prices CHECK (OriginalPriceSnapshot >= 0 AND DiscountAmountSnapshot >= 0 AND FinalAmountSnapshot >= 0 AND DiscountAmountSnapshot <= OriginalPriceSnapshot AND FinalAmountSnapshot = OriginalPriceSnapshot - DiscountAmountSnapshot),
    CONSTRAINT CK_CoursePayments_DiscountSnapshot CHECK ((AppliedDiscountId IS NULL AND DiscountTypeSnapshot IS NULL AND DiscountValueSnapshot IS NULL AND DiscountAmountSnapshot = 0) OR (AppliedDiscountId IS NOT NULL AND DiscountTypeSnapshot IS NOT NULL AND DiscountTypeSnapshot IN (N'Fixed', N'Percentage') AND DiscountValueSnapshot IS NOT NULL AND DiscountValueSnapshot >= 0)),
    CONSTRAINT CK_CoursePayments_Method CHECK (PaymentMethod IN (N'Fawry', N'VodafoneCash', N'Cash')),
    CONSTRAINT CK_CoursePayments_Status CHECK (Status IN (N'Pending', N'Confirmed', N'Cancelled')),
    CONSTRAINT CK_CoursePayments_Confirmed CHECK ((Status = N'Confirmed' AND ConfirmedAt IS NOT NULL) OR (Status <> N'Confirmed' AND ConfirmedAt IS NULL))
);
GO

CREATE UNIQUE INDEX UX_CoursePayments_Enrollment ON dbo.CoursePayments(CourseEnrollmentId) WHERE CourseEnrollmentId IS NOT NULL;
CREATE INDEX IX_CoursePayments_StatusDate ON dbo.CoursePayments(Status, CreatedAt);
CREATE INDEX IX_CoursePayments_StudentDate ON dbo.CoursePayments(StudentPersonIdSnapshot, CreatedAt);
GO

CREATE TABLE dbo.CoursePaymentReceipts
(
    CoursePaymentReceiptId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CoursePaymentReceipts PRIMARY KEY,
    CoursePaymentId BIGINT NOT NULL,
    ImageData VARBINARY(MAX) NULL,
    ImageContentType NVARCHAR(100) NOT NULL,
    OriginalFileName NVARCHAR(255) NOT NULL,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_CoursePaymentReceipts_Status DEFAULT N'Pending',
    SubmittedAt DATETIME2(0) NOT NULL CONSTRAINT DF_CoursePaymentReceipts_SubmittedAt DEFAULT SYSUTCDATETIME(),
    ReviewedByPersonId BIGINT NULL,
    ReviewerNameSnapshot NVARCHAR(200) NULL,
    ReviewedAt DATETIME2(0) NULL,
    ReviewNotes NVARCHAR(1000) NULL,
    ImageDeleteAfter DATETIME2(0) NULL,
    ImageDeletedAt DATETIME2(0) NULL,
    CONSTRAINT FK_CoursePaymentReceipts_Payments FOREIGN KEY (CoursePaymentId) REFERENCES dbo.CoursePayments(CoursePaymentId),
    CONSTRAINT FK_CoursePaymentReceipts_Reviewer FOREIGN KEY (ReviewedByPersonId) REFERENCES dbo.People(PersonId) ON DELETE SET NULL,
    CONSTRAINT CK_CoursePaymentReceipts_Status CHECK (Status IN (N'Pending', N'Accepted', N'Rejected')),
    CONSTRAINT CK_CoursePaymentReceipts_Image CHECK ((Status = N'Pending' AND ImageData IS NOT NULL) OR Status <> N'Pending'),
    CONSTRAINT CK_CoursePaymentReceipts_Deleted CHECK (ImageDeletedAt IS NULL OR (ImageData IS NULL AND ImageDeleteAfter IS NOT NULL AND ImageDeletedAt >= ImageDeleteAfter)),
    CONSTRAINT CK_CoursePaymentReceipts_ReviewState CHECK ((Status = N'Pending' AND ReviewedAt IS NULL AND ReviewerNameSnapshot IS NULL AND ImageDeleteAfter IS NULL) OR (Status IN (N'Accepted', N'Rejected') AND ReviewedAt IS NOT NULL AND ReviewerNameSnapshot IS NOT NULL AND ImageDeleteAfter IS NOT NULL AND ImageDeleteAfter = DATEADD(DAY, 7, ReviewedAt)))
);
GO

CREATE UNIQUE INDEX UX_CoursePaymentReceipts_OnePending ON dbo.CoursePaymentReceipts(CoursePaymentId) WHERE Status = N'Pending';
CREATE INDEX IX_CoursePaymentReceipts_Review ON dbo.CoursePaymentReceipts(Status, SubmittedAt);
GO

/* Commission configuration and monthly statements */
CREATE TABLE dbo.CourseCommissionSettings
(
    CourseCommissionSettingId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CourseCommissionSettings PRIMARY KEY,
    CourseId BIGINT NULL,
    CourseIdSnapshot BIGINT NOT NULL,
    CourseTitleSnapshot NVARCHAR(200) NOT NULL,
    TeacherSpaceIdSnapshot BIGINT NOT NULL,
    CommissionType NVARCHAR(20) NOT NULL,
    CommissionValue DECIMAL(12,2) NOT NULL,
    EffectiveFrom DATETIME2(0) NOT NULL,
    EffectiveTo DATETIME2(0) NULL,
    ConfiguredByPersonId BIGINT NOT NULL,
    CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_CourseCommissionSettings_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_CourseCommissionSettings_Courses FOREIGN KEY (CourseId) REFERENCES dbo.Courses(CourseId) ON DELETE SET NULL,
    CONSTRAINT FK_CourseCommissionSettings_ConfiguredBy FOREIGN KEY (ConfiguredByPersonId) REFERENCES dbo.People(PersonId),
    CONSTRAINT CK_CourseCommissionSettings_Type CHECK (CommissionType IN (N'Percentage', N'FixedPerStudent')),
    CONSTRAINT CK_CourseCommissionSettings_Value CHECK (CommissionValue >= 0 AND (CommissionType <> N'Percentage' OR CommissionValue <= 100)),
    CONSTRAINT CK_CourseCommissionSettings_Dates CHECK (EffectiveTo IS NULL OR EffectiveFrom < EffectiveTo)
);
GO

CREATE UNIQUE INDEX UX_CourseCommissionSettings_Current ON dbo.CourseCommissionSettings(CourseId) WHERE CourseId IS NOT NULL AND EffectiveTo IS NULL;
CREATE INDEX IX_CourseCommissionSettings_Effective ON dbo.CourseCommissionSettings(CourseIdSnapshot, EffectiveFrom, EffectiveTo);
GO

CREATE TABLE dbo.MonthlyCommissionStatements
(
    MonthlyCommissionStatementId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MonthlyCommissionStatements PRIMARY KEY,
    TeacherSpaceId BIGINT NULL,
    TeacherSpaceIdSnapshot BIGINT NOT NULL,
    TeacherSpaceNameSnapshot NVARCHAR(200) NOT NULL,
    TeacherPersonIdSnapshot BIGINT NOT NULL,
    TeacherNameSnapshot NVARCHAR(200) NOT NULL,
    TeacherPhoneSnapshot NVARCHAR(32) NOT NULL,
    BillingYear SMALLINT NOT NULL,
    BillingMonth TINYINT NOT NULL,
    PeriodStart DATE NOT NULL,
    PeriodEnd DATE NOT NULL,
    DueAt DATETIME2(0) NOT NULL,
    CurrentDueAt DATETIME2(0) NOT NULL,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_MonthlyCommissionStatements_Status DEFAULT N'Generated',
    TotalAmountDue DECIMAL(12,2) NOT NULL CONSTRAINT DF_MonthlyCommissionStatements_Total DEFAULT (0),
    GeneratedAt DATETIME2(0) NOT NULL CONSTRAINT DF_MonthlyCommissionStatements_GeneratedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_MonthlyCommissionStatements_Spaces FOREIGN KEY (TeacherSpaceId) REFERENCES dbo.TeacherSpaces(TeacherSpaceId) ON DELETE SET NULL,
    CONSTRAINT UQ_MonthlyCommissionStatements_SpacePeriod UNIQUE (TeacherSpaceIdSnapshot, BillingYear, BillingMonth),
    CONSTRAINT CK_MonthlyCommissionStatements_Month CHECK (BillingMonth BETWEEN 1 AND 12),
    CONSTRAINT CK_MonthlyCommissionStatements_Period CHECK (PeriodStart <= PeriodEnd),
    CONSTRAINT CK_MonthlyCommissionStatements_Amount CHECK (TotalAmountDue >= 0),
    CONSTRAINT CK_MonthlyCommissionStatements_Status CHECK (Status IN (N'Generated', N'PendingPayment', N'Confirmed', N'Overdue', N'Waived'))
);

CREATE TABLE dbo.CommissionDueDateChanges
(
    CommissionDueDateChangeId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CommissionDueDateChanges PRIMARY KEY,
    MonthlyCommissionStatementId BIGINT NOT NULL,
    ChangeType NVARCHAR(20) NOT NULL,
    PreviousDueAt DATETIME2(0) NOT NULL,
    NewDueAt DATETIME2(0) NULL,
    Reason NVARCHAR(1000) NOT NULL,
    ChangedByPersonId BIGINT NOT NULL,
    ChangedByNameSnapshot NVARCHAR(200) NOT NULL,
    ChangedAt DATETIME2(0) NOT NULL CONSTRAINT DF_CommissionDueDateChanges_ChangedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_CommissionDueDateChanges_Statements FOREIGN KEY (MonthlyCommissionStatementId) REFERENCES dbo.MonthlyCommissionStatements(MonthlyCommissionStatementId),
    CONSTRAINT FK_CommissionDueDateChanges_Actor FOREIGN KEY (ChangedByPersonId) REFERENCES dbo.People(PersonId),
    CONSTRAINT CK_CommissionDueDateChanges_Type CHECK (ChangeType IN (N'Extension', N'Exception', N'Waiver')),
    CONSTRAINT CK_CommissionDueDateChanges_NewDate CHECK ((ChangeType = N'Waiver' AND NewDueAt IS NULL) OR (ChangeType IN (N'Extension', N'Exception') AND NewDueAt IS NOT NULL))
);

CREATE TABLE dbo.MonthlyCourseDues
(
    MonthlyCourseDueId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MonthlyCourseDues PRIMARY KEY,
    MonthlyCommissionStatementId BIGINT NOT NULL,
    CourseId BIGINT NULL,
    CourseIdSnapshot BIGINT NOT NULL,
    CourseTitleSnapshot NVARCHAR(200) NOT NULL,
    CountedStudentCount INT NOT NULL CONSTRAINT DF_MonthlyCourseDues_Count DEFAULT (0),
    AmountDue DECIMAL(12,2) NOT NULL CONSTRAINT DF_MonthlyCourseDues_Amount DEFAULT (0),
    CalculatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_MonthlyCourseDues_CalculatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_MonthlyCourseDues_Statements FOREIGN KEY (MonthlyCommissionStatementId) REFERENCES dbo.MonthlyCommissionStatements(MonthlyCommissionStatementId),
    CONSTRAINT FK_MonthlyCourseDues_Courses FOREIGN KEY (CourseId) REFERENCES dbo.Courses(CourseId) ON DELETE SET NULL,
    CONSTRAINT UQ_MonthlyCourseDues_StatementCourse UNIQUE (MonthlyCommissionStatementId, CourseIdSnapshot),
    CONSTRAINT CK_MonthlyCourseDues_Values CHECK (CountedStudentCount >= 0 AND AmountDue >= 0)
);
GO

CREATE INDEX IX_MonthlyCommissionStatements_PeriodStatus ON dbo.MonthlyCommissionStatements(BillingYear, BillingMonth, Status);
CREATE INDEX IX_MonthlyCourseDues_Course ON dbo.MonthlyCourseDues(CourseIdSnapshot, MonthlyCommissionStatementId);
CREATE INDEX IX_CommissionDueDateChanges_StatementTime ON dbo.CommissionDueDateChanges(MonthlyCommissionStatementId, ChangedAt);
GO

CREATE TABLE dbo.CourseCommissionStudents
(
    CourseCommissionStudentId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CourseCommissionStudents PRIMARY KEY,
    CourseId BIGINT NULL,
    CourseIdSnapshot BIGINT NOT NULL,
    CourseTitleSnapshot NVARCHAR(200) NOT NULL,
    StudentPersonId BIGINT NOT NULL,
    StudentNameSnapshot NVARCHAR(200) NOT NULL,
    StudentPhoneSnapshot NVARCHAR(32) NOT NULL,
    FirstCourseEnrollmentId BIGINT NULL,
    FirstCourseEnrollmentIdSnapshot BIGINT NOT NULL,
    FirstEnrolledAt DATETIME2(0) NOT NULL,
    CourseCommissionSettingId BIGINT NULL,
    CommissionTypeSnapshot NVARCHAR(20) NOT NULL,
    CommissionValueSnapshot DECIMAL(12,2) NOT NULL,
    OriginalCoursePriceSnapshot DECIMAL(12,2) NOT NULL,
    CommissionAmountSnapshot DECIMAL(12,2) NOT NULL,
    MonthlyCourseDueId BIGINT NULL,
    CONSTRAINT FK_CourseCommissionStudents_Courses FOREIGN KEY (CourseId) REFERENCES dbo.Courses(CourseId) ON DELETE SET NULL,
    CONSTRAINT FK_CourseCommissionStudents_Students FOREIGN KEY (StudentPersonId) REFERENCES dbo.StudentProfiles(PersonId),
    CONSTRAINT FK_CourseCommissionStudents_Enrollments FOREIGN KEY (FirstCourseEnrollmentId) REFERENCES dbo.CourseEnrollments(CourseEnrollmentId) ON DELETE SET NULL,
    CONSTRAINT FK_CourseCommissionStudents_Settings FOREIGN KEY (CourseCommissionSettingId) REFERENCES dbo.CourseCommissionSettings(CourseCommissionSettingId) ON DELETE SET NULL,
    CONSTRAINT FK_CourseCommissionStudents_Dues FOREIGN KEY (MonthlyCourseDueId) REFERENCES dbo.MonthlyCourseDues(MonthlyCourseDueId) ON DELETE SET NULL,
    CONSTRAINT UQ_CourseCommissionStudents_Lifetime UNIQUE (CourseIdSnapshot, StudentPersonId),
    CONSTRAINT CK_CourseCommissionStudents_Type CHECK (CommissionTypeSnapshot IN (N'Percentage', N'FixedPerStudent')),
    CONSTRAINT CK_CourseCommissionStudents_Amounts CHECK (CommissionValueSnapshot >= 0 AND OriginalCoursePriceSnapshot >= 0 AND CommissionAmountSnapshot >= 0)
);
GO

CREATE UNIQUE INDEX UX_CourseCommissionStudents_FirstEnrollment ON dbo.CourseCommissionStudents(FirstCourseEnrollmentId) WHERE FirstCourseEnrollmentId IS NOT NULL;
CREATE INDEX IX_CourseCommissionStudents_MonthDue ON dbo.CourseCommissionStudents(MonthlyCourseDueId, FirstEnrolledAt);
CREATE INDEX IX_CourseCommissionStudents_Student ON dbo.CourseCommissionStudents(StudentPersonId, CourseIdSnapshot);
GO

CREATE TABLE dbo.MonthlyCommissionSettlements
(
    MonthlyCommissionSettlementId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MonthlyCommissionSettlements PRIMARY KEY,
    MonthlyCommissionStatementId BIGINT NOT NULL,
    AmountSnapshot DECIMAL(12,2) NOT NULL,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_MonthlyCommissionSettlements_Status DEFAULT N'Pending',
    CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_MonthlyCommissionSettlements_CreatedAt DEFAULT SYSUTCDATETIME(),
    ConfirmedAt DATETIME2(0) NULL,
    CONSTRAINT UQ_MonthlyCommissionSettlements_Statement UNIQUE (MonthlyCommissionStatementId),
    CONSTRAINT FK_MonthlyCommissionSettlements_Statements FOREIGN KEY (MonthlyCommissionStatementId) REFERENCES dbo.MonthlyCommissionStatements(MonthlyCommissionStatementId),
    CONSTRAINT CK_MonthlyCommissionSettlements_Amount CHECK (AmountSnapshot >= 0),
    CONSTRAINT CK_MonthlyCommissionSettlements_Status CHECK (Status IN (N'Pending', N'Confirmed', N'Cancelled')),
    CONSTRAINT CK_MonthlyCommissionSettlements_Confirmed CHECK ((Status = N'Confirmed' AND ConfirmedAt IS NOT NULL) OR (Status <> N'Confirmed' AND ConfirmedAt IS NULL))
);

CREATE TABLE dbo.MonthlyCommissionSettlementReceipts
(
    MonthlyCommissionSettlementReceiptId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MonthlyCommissionSettlementReceipts PRIMARY KEY,
    MonthlyCommissionSettlementId BIGINT NOT NULL,
    ImageData VARBINARY(MAX) NULL,
    ImageContentType NVARCHAR(100) NOT NULL,
    OriginalFileName NVARCHAR(255) NOT NULL,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_MonthlyCommissionSettlementReceipts_Status DEFAULT N'Pending',
    SubmittedAt DATETIME2(0) NOT NULL CONSTRAINT DF_MonthlyCommissionSettlementReceipts_SubmittedAt DEFAULT SYSUTCDATETIME(),
    ReviewedByPersonId BIGINT NULL,
    ReviewerNameSnapshot NVARCHAR(200) NULL,
    ReviewedAt DATETIME2(0) NULL,
    ReviewNotes NVARCHAR(1000) NULL,
    ImageDeleteAfter DATETIME2(0) NULL,
    ImageDeletedAt DATETIME2(0) NULL,
    CONSTRAINT FK_MonthlyCommissionSettlementReceipts_Settlements FOREIGN KEY (MonthlyCommissionSettlementId) REFERENCES dbo.MonthlyCommissionSettlements(MonthlyCommissionSettlementId),
    CONSTRAINT FK_MonthlyCommissionSettlementReceipts_Reviewer FOREIGN KEY (ReviewedByPersonId) REFERENCES dbo.People(PersonId) ON DELETE SET NULL,
    CONSTRAINT CK_MonthlyCommissionSettlementReceipts_Status CHECK (Status IN (N'Pending', N'Accepted', N'Rejected')),
    CONSTRAINT CK_MonthlyCommissionSettlementReceipts_Image CHECK ((Status = N'Pending' AND ImageData IS NOT NULL) OR Status <> N'Pending'),
    CONSTRAINT CK_MonthlyCommissionSettlementReceipts_Deleted CHECK (ImageDeletedAt IS NULL OR (ImageData IS NULL AND ImageDeleteAfter IS NOT NULL AND ImageDeletedAt >= ImageDeleteAfter)),
    CONSTRAINT CK_MonthlyCommissionSettlementReceipts_ReviewState CHECK ((Status = N'Pending' AND ReviewedAt IS NULL AND ReviewerNameSnapshot IS NULL AND ImageDeleteAfter IS NULL) OR (Status IN (N'Accepted', N'Rejected') AND ReviewedAt IS NOT NULL AND ReviewerNameSnapshot IS NOT NULL AND ImageDeleteAfter IS NOT NULL AND ImageDeleteAfter = DATEADD(DAY, 7, ReviewedAt)))
);
GO

CREATE UNIQUE INDEX UX_MonthlyCommissionSettlementReceipts_OnePending ON dbo.MonthlyCommissionSettlementReceipts(MonthlyCommissionSettlementId) WHERE Status = N'Pending';
CREATE INDEX IX_MonthlyCommissionSettlementReceipts_Review ON dbo.MonthlyCommissionSettlementReceipts(Status, SubmittedAt);
GO

/* Annual preservation */
CREATE TABLE dbo.SpacePreservationRecords
(
    SpacePreservationRecordId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SpacePreservationRecords PRIMARY KEY,
    TeacherSpaceId BIGINT NULL,
    TeacherSpaceIdSnapshot BIGINT NOT NULL,
    TeacherSpaceNameSnapshot NVARCHAR(200) NOT NULL,
    TeacherPersonIdSnapshot BIGINT NOT NULL,
    TeacherNameSnapshot NVARCHAR(200) NOT NULL,
    TeacherPhoneSnapshot NVARCHAR(32) NOT NULL,
    AcademicYearId BIGINT NOT NULL,
    PreservationPriceSnapshot DECIMAL(12,2) NOT NULL,
    GracePeriodDaysSnapshot SMALLINT NOT NULL,
    GraceEndsAt DATETIME2(0) NOT NULL,
    Status NVARCHAR(25) NOT NULL CONSTRAINT DF_SpacePreservationRecords_Status DEFAULT N'Required',
    CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_SpacePreservationRecords_CreatedAt DEFAULT SYSUTCDATETIME(),
    ConfirmedAt DATETIME2(0) NULL,
    CONSTRAINT FK_SpacePreservationRecords_Spaces FOREIGN KEY (TeacherSpaceId) REFERENCES dbo.TeacherSpaces(TeacherSpaceId) ON DELETE SET NULL,
    CONSTRAINT FK_SpacePreservationRecords_AcademicYears FOREIGN KEY (AcademicYearId) REFERENCES dbo.AcademicYears(AcademicYearId),
    CONSTRAINT UQ_SpacePreservationRecords_SpaceYear UNIQUE (TeacherSpaceIdSnapshot, AcademicYearId),
    CONSTRAINT UQ_SpacePreservationRecords_IdAcademicYear UNIQUE (SpacePreservationRecordId, AcademicYearId),
    CONSTRAINT CK_SpacePreservationRecords_Price CHECK (PreservationPriceSnapshot >= 0),
    CONSTRAINT CK_SpacePreservationRecords_Grace CHECK (GracePeriodDaysSnapshot >= 0),
    CONSTRAINT CK_SpacePreservationRecords_Status CHECK (Status IN (N'Required', N'PendingReview', N'Confirmed', N'Overdue', N'EligibleForDeletion')),
    CONSTRAINT CK_SpacePreservationRecords_Confirmed CHECK ((Status = N'Confirmed' AND ConfirmedAt IS NOT NULL) OR (Status <> N'Confirmed' AND ConfirmedAt IS NULL))
);

CREATE TABLE dbo.PreservationReceiptSubmissions
(
    PreservationReceiptSubmissionId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PreservationReceiptSubmissions PRIMARY KEY,
    SpacePreservationRecordId BIGINT NOT NULL,
    ImageData VARBINARY(MAX) NULL,
    ImageContentType NVARCHAR(100) NOT NULL,
    OriginalFileName NVARCHAR(255) NOT NULL,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_PreservationReceiptSubmissions_Status DEFAULT N'Pending',
    SubmittedAt DATETIME2(0) NOT NULL CONSTRAINT DF_PreservationReceiptSubmissions_SubmittedAt DEFAULT SYSUTCDATETIME(),
    ReviewedByPersonId BIGINT NULL,
    ReviewerNameSnapshot NVARCHAR(200) NULL,
    ReviewedAt DATETIME2(0) NULL,
    ReviewNotes NVARCHAR(1000) NULL,
    ImageDeleteAfter DATETIME2(0) NULL,
    ImageDeletedAt DATETIME2(0) NULL,
    CONSTRAINT FK_PreservationReceiptSubmissions_Records FOREIGN KEY (SpacePreservationRecordId) REFERENCES dbo.SpacePreservationRecords(SpacePreservationRecordId),
    CONSTRAINT FK_PreservationReceiptSubmissions_Reviewer FOREIGN KEY (ReviewedByPersonId) REFERENCES dbo.People(PersonId) ON DELETE SET NULL,
    CONSTRAINT CK_PreservationReceiptSubmissions_Status CHECK (Status IN (N'Pending', N'Accepted', N'Rejected')),
    CONSTRAINT CK_PreservationReceiptSubmissions_Image CHECK ((Status = N'Pending' AND ImageData IS NOT NULL) OR Status <> N'Pending'),
    CONSTRAINT CK_PreservationReceiptSubmissions_Deleted CHECK (ImageDeletedAt IS NULL OR (ImageData IS NULL AND ImageDeleteAfter IS NOT NULL AND ImageDeletedAt >= ImageDeleteAfter)),
    CONSTRAINT CK_PreservationReceiptSubmissions_ReviewState CHECK ((Status = N'Pending' AND ReviewedAt IS NULL AND ReviewerNameSnapshot IS NULL AND ImageDeleteAfter IS NULL) OR (Status IN (N'Accepted', N'Rejected') AND ReviewedAt IS NOT NULL AND ReviewerNameSnapshot IS NOT NULL AND ImageDeleteAfter IS NOT NULL AND ImageDeleteAfter = DATEADD(DAY, 7, ReviewedAt)))
);

ALTER TABLE dbo.StudentStudyYearHistory
    ADD CONSTRAINT FK_StudentStudyYearHistory_QualifyingPreservation
        FOREIGN KEY (QualifyingPreservationRecordId, AcademicYearId)
        REFERENCES dbo.SpacePreservationRecords(SpacePreservationRecordId, AcademicYearId);
GO

CREATE UNIQUE INDEX UX_PreservationReceiptSubmissions_OnePending ON dbo.PreservationReceiptSubmissions(SpacePreservationRecordId) WHERE Status = N'Pending';
CREATE INDEX IX_PreservationRecords_StatusGrace ON dbo.SpacePreservationRecords(Status, GraceEndsAt);
CREATE INDEX IX_PreservationReceipts_Review ON dbo.PreservationReceiptSubmissions(Status, SubmittedAt);
CREATE INDEX IX_StudentStudyYearHistory_Preservation ON dbo.StudentStudyYearHistory(QualifyingPreservationRecordId);
GO

/* Assessments */
CREATE TABLE dbo.Assessments
(
    AssessmentId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Assessments PRIMARY KEY,
    CourseId BIGINT NOT NULL,
    Title NVARCHAR(200) NOT NULL,
    Description NVARCHAR(MAX) NULL,
    AssessmentType NVARCHAR(20) NOT NULL,
    IsPublished BIT NOT NULL CONSTRAINT DF_Assessments_IsPublished DEFAULT (0),
    MaximumAttempts TINYINT NOT NULL CONSTRAINT DF_Assessments_MaximumAttempts DEFAULT (1),
    TimeLimitMinutes SMALLINT NULL,
    RandomizeQuestions BIT NOT NULL CONSTRAINT DF_Assessments_RandomizeQuestions DEFAULT (0),
    RandomizeOptions BIT NOT NULL CONSTRAINT DF_Assessments_RandomizeOptions DEFAULT (0),
    AvailableAt DATETIME2(0) NULL,
    ClosedAt DATETIME2(0) NULL,
    CorrectAnswersRevealedAt DATETIME2(0) NULL,
    CorrectAnswersRevealedByPersonId BIGINT NULL,
    CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Assessments_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Assessments_UpdatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_Assessments_Courses FOREIGN KEY (CourseId) REFERENCES dbo.Courses(CourseId),
    CONSTRAINT FK_Assessments_RevealedBy FOREIGN KEY (CorrectAnswersRevealedByPersonId) REFERENCES dbo.People(PersonId),
    CONSTRAINT CK_Assessments_Type CHECK (AssessmentType IN (N'Exam', N'Assignment')),
    CONSTRAINT CK_Assessments_MaxAttempts CHECK (MaximumAttempts = 1),
    CONSTRAINT CK_Assessments_TimeLimit CHECK (TimeLimitMinutes IS NULL OR TimeLimitMinutes > 0),
    CONSTRAINT CK_Assessments_Reveal CHECK (CorrectAnswersRevealedAt IS NULL OR (ClosedAt IS NOT NULL AND CorrectAnswersRevealedByPersonId IS NOT NULL))
);

CREATE TABLE dbo.AssessmentSectionGates
(
    AssessmentId BIGINT NOT NULL CONSTRAINT PK_AssessmentSectionGates PRIMARY KEY,
    CourseSectionId BIGINT NOT NULL,
    RequiredScorePercentage DECIMAL(5,2) NOT NULL,
    CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_AssessmentSectionGates_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_AssessmentSectionGates_UpdatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT UQ_AssessmentSectionGates_CourseSection UNIQUE (CourseSectionId),
    CONSTRAINT FK_AssessmentSectionGates_Assessments FOREIGN KEY (AssessmentId) REFERENCES dbo.Assessments(AssessmentId),
    CONSTRAINT FK_AssessmentSectionGates_CourseSections FOREIGN KEY (CourseSectionId) REFERENCES dbo.CourseSections(CourseSectionId),
    CONSTRAINT CK_AssessmentSectionGates_Percentage CHECK (RequiredScorePercentage BETWEEN 0 AND 100)
);

CREATE TABLE dbo.AssessmentQuestions
(
    AssessmentQuestionId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AssessmentQuestions PRIMARY KEY,
    AssessmentId BIGINT NOT NULL,
    QuestionType NVARCHAR(20) NOT NULL,
    QuestionText NVARCHAR(MAX) NOT NULL,
    SortOrder INT NOT NULL,
    MaximumMarks DECIMAL(8,2) NOT NULL,
    TrueFalseCorrectAnswer BIT NULL,
    CONSTRAINT FK_AssessmentQuestions_Assessments FOREIGN KEY (AssessmentId) REFERENCES dbo.Assessments(AssessmentId),
    CONSTRAINT CK_AssessmentQuestions_Type CHECK (QuestionType IN (N'MultipleChoice', N'TrueFalse', N'Essay')),
    CONSTRAINT CK_AssessmentQuestions_Sort CHECK (SortOrder >= 0),
    CONSTRAINT CK_AssessmentQuestions_Marks CHECK (MaximumMarks >= 0),
    CONSTRAINT CK_AssessmentQuestions_TrueFalse CHECK ((QuestionType = N'TrueFalse' AND TrueFalseCorrectAnswer IS NOT NULL) OR (QuestionType <> N'TrueFalse' AND TrueFalseCorrectAnswer IS NULL)),
    CONSTRAINT UQ_AssessmentQuestions_Order UNIQUE (AssessmentId, SortOrder)
);

CREATE TABLE dbo.AssessmentQuestionOptions
(
    AssessmentQuestionOptionId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AssessmentQuestionOptions PRIMARY KEY,
    AssessmentQuestionId BIGINT NOT NULL,
    OptionText NVARCHAR(1000) NOT NULL,
    SortOrder INT NOT NULL,
    IsCorrect BIT NOT NULL CONSTRAINT DF_AssessmentQuestionOptions_IsCorrect DEFAULT (0),
    CONSTRAINT FK_AssessmentQuestionOptions_Questions FOREIGN KEY (AssessmentQuestionId) REFERENCES dbo.AssessmentQuestions(AssessmentQuestionId),
    CONSTRAINT CK_AssessmentQuestionOptions_Sort CHECK (SortOrder >= 0),
    CONSTRAINT UQ_AssessmentQuestionOptions_Order UNIQUE (AssessmentQuestionId, SortOrder),
    CONSTRAINT UQ_AssessmentQuestionOptions_IdQuestion UNIQUE (AssessmentQuestionOptionId, AssessmentQuestionId)
);

CREATE TABLE dbo.AssessmentQuestionImages
(
    AssessmentQuestionImageId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AssessmentQuestionImages PRIMARY KEY,
    AssessmentQuestionId BIGINT NOT NULL,
    ImageData VARBINARY(MAX) NOT NULL,
    ImageContentType NVARCHAR(100) NOT NULL,
    OriginalFileName NVARCHAR(255) NOT NULL,
    SortOrder INT NOT NULL,
    CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_AssessmentQuestionImages_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_AssessmentQuestionImages_Questions FOREIGN KEY (AssessmentQuestionId) REFERENCES dbo.AssessmentQuestions(AssessmentQuestionId),
    CONSTRAINT CK_AssessmentQuestionImages_Sort CHECK (SortOrder >= 0),
    CONSTRAINT UQ_AssessmentQuestionImages_Order UNIQUE (AssessmentQuestionId, SortOrder)
);
GO

CREATE UNIQUE INDEX UX_AssessmentQuestionOptions_OneCorrect
    ON dbo.AssessmentQuestionOptions(AssessmentQuestionId) WHERE IsCorrect = 1;
CREATE INDEX IX_Assessments_CoursePublished ON dbo.Assessments(CourseId, IsPublished, AvailableAt);
GO

CREATE TABLE dbo.AssessmentAttempts
(
    AssessmentAttemptId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AssessmentAttempts PRIMARY KEY,
    AssessmentId BIGINT NOT NULL,
    CourseEnrollmentId BIGINT NOT NULL,
    AttemptNumber TINYINT NOT NULL CONSTRAINT DF_AssessmentAttempts_AttemptNumber DEFAULT (1),
    StartedAt DATETIME2(0) NOT NULL CONSTRAINT DF_AssessmentAttempts_StartedAt DEFAULT SYSUTCDATETIME(),
    SubmittedAt DATETIME2(0) NULL,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_AssessmentAttempts_Status DEFAULT N'InProgress',
    TotalMarks DECIMAL(8,2) NULL,
    EarnedMarks DECIMAL(8,2) NULL,
    GradingStatus NVARCHAR(20) NOT NULL CONSTRAINT DF_AssessmentAttempts_GradingStatus DEFAULT N'NotStarted',
    CONSTRAINT UQ_AssessmentAttempts_AttemptNumber UNIQUE (AssessmentId, CourseEnrollmentId, AttemptNumber),
    CONSTRAINT FK_AssessmentAttempts_Assessments FOREIGN KEY (AssessmentId) REFERENCES dbo.Assessments(AssessmentId),
    CONSTRAINT FK_AssessmentAttempts_Enrollments FOREIGN KEY (CourseEnrollmentId) REFERENCES dbo.CourseEnrollments(CourseEnrollmentId),
    CONSTRAINT CK_AssessmentAttempts_Number CHECK (AttemptNumber >= 1),
    CONSTRAINT CK_AssessmentAttempts_Status CHECK (Status IN (N'InProgress', N'Submitted', N'Graded', N'Expired')),
    CONSTRAINT CK_AssessmentAttempts_Grading CHECK (GradingStatus IN (N'NotStarted', N'PartiallyGraded', N'Complete')),
    CONSTRAINT CK_AssessmentAttempts_Marks CHECK ((TotalMarks IS NULL OR TotalMarks >= 0) AND (EarnedMarks IS NULL OR EarnedMarks >= 0) AND (TotalMarks IS NULL OR EarnedMarks IS NULL OR EarnedMarks <= TotalMarks))
);

CREATE TABLE dbo.StudentAnswers
(
    StudentAnswerId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_StudentAnswers PRIMARY KEY,
    AssessmentAttemptId BIGINT NOT NULL,
    AssessmentQuestionId BIGINT NOT NULL,
    SelectedOptionId BIGINT NULL,
    BooleanAnswer BIT NULL,
    EssayText NVARCHAR(MAX) NULL,
    EarnedMarks DECIMAL(8,2) NULL,
    IsCorrect BIT NULL,
    GradingStatus NVARCHAR(20) NOT NULL CONSTRAINT DF_StudentAnswers_GradingStatus DEFAULT N'Pending',
    TeacherFeedback NVARCHAR(MAX) NULL,
    GradedAt DATETIME2(0) NULL,
    GraderPersonId BIGINT NULL,
    GraderNameSnapshot NVARCHAR(200) NULL,
    CONSTRAINT UQ_StudentAnswers_AttemptQuestion UNIQUE (AssessmentAttemptId, AssessmentQuestionId),
    CONSTRAINT FK_StudentAnswers_Attempts FOREIGN KEY (AssessmentAttemptId) REFERENCES dbo.AssessmentAttempts(AssessmentAttemptId),
    CONSTRAINT FK_StudentAnswers_Questions FOREIGN KEY (AssessmentQuestionId) REFERENCES dbo.AssessmentQuestions(AssessmentQuestionId),
    CONSTRAINT FK_StudentAnswers_Options FOREIGN KEY (SelectedOptionId, AssessmentQuestionId) REFERENCES dbo.AssessmentQuestionOptions(AssessmentQuestionOptionId, AssessmentQuestionId),
    CONSTRAINT FK_StudentAnswers_Grader FOREIGN KEY (GraderPersonId) REFERENCES dbo.People(PersonId),
    CONSTRAINT CK_StudentAnswers_GradingStatus CHECK (GradingStatus IN (N'Pending', N'AutoGraded', N'AwaitingManual', N'ManuallyGraded')),
    CONSTRAINT CK_StudentAnswers_EarnedMarks CHECK (EarnedMarks IS NULL OR EarnedMarks >= 0)
);
GO

CREATE INDEX IX_AssessmentAttempts_Enrollment ON dbo.AssessmentAttempts(CourseEnrollmentId, AssessmentId);
CREATE INDEX IX_AssessmentAttempts_Grading ON dbo.AssessmentAttempts(GradingStatus, SubmittedAt);
CREATE INDEX IX_StudentAnswers_EssayGrading ON dbo.StudentAnswers(GradingStatus, GradedAt) WHERE GradingStatus = N'AwaitingManual';
GO

CREATE TABLE dbo.TeacherPosts
(
    TeacherPostId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TeacherPosts PRIMARY KEY,
    TeacherSpaceId BIGINT NOT NULL,
    CreatedByPersonId BIGINT NOT NULL,
    Content NVARCHAR(MAX) NOT NULL,
    Audience NVARCHAR(20) NOT NULL,
    CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_TeacherPosts_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_TeacherPosts_UpdatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_TeacherPosts_Spaces FOREIGN KEY (TeacherSpaceId) REFERENCES dbo.TeacherSpaces(TeacherSpaceId),
    CONSTRAINT FK_TeacherPosts_Creator FOREIGN KEY (CreatedByPersonId) REFERENCES dbo.People(PersonId),
    CONSTRAINT CK_TeacherPosts_Audience CHECK (Audience IN (N'OnlineOnly', N'OfflineOnly', N'Both'))
);
GO

CREATE INDEX IX_TeacherPosts_SpaceCreated ON dbo.TeacherPosts(TeacherSpaceId, CreatedAt DESC);
GO

/* Independent blocking reasons and space status history */
CREATE TABLE dbo.SpaceBlockingReasons
(
    SpaceBlockingReasonId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SpaceBlockingReasons PRIMARY KEY,
    TeacherSpaceId BIGINT NOT NULL,
    ReasonType NVARCHAR(30) NOT NULL,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_SpaceBlockingReasons_Status DEFAULT N'Active',
    MonthlyCommissionStatementId BIGINT NULL,
    TeacherSubscriptionId BIGINT NULL,
    SpacePreservationRecordId BIGINT NULL,
    Details NVARCHAR(1000) NULL,
    CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_SpaceBlockingReasons_CreatedAt DEFAULT SYSUTCDATETIME(),
    CreatedByPersonId BIGINT NULL,
    ResolvedAt DATETIME2(0) NULL,
    ResolvedByPersonId BIGINT NULL,
    CONSTRAINT FK_SpaceBlockingReasons_Spaces FOREIGN KEY (TeacherSpaceId) REFERENCES dbo.TeacherSpaces(TeacherSpaceId),
    CONSTRAINT FK_SpaceBlockingReasons_Commission FOREIGN KEY (MonthlyCommissionStatementId) REFERENCES dbo.MonthlyCommissionStatements(MonthlyCommissionStatementId),
    CONSTRAINT FK_SpaceBlockingReasons_Subscription FOREIGN KEY (TeacherSubscriptionId) REFERENCES dbo.TeacherSubscriptions(TeacherSubscriptionId),
    CONSTRAINT FK_SpaceBlockingReasons_Preservation FOREIGN KEY (SpacePreservationRecordId) REFERENCES dbo.SpacePreservationRecords(SpacePreservationRecordId),
    CONSTRAINT FK_SpaceBlockingReasons_CreatedBy FOREIGN KEY (CreatedByPersonId) REFERENCES dbo.People(PersonId),
    CONSTRAINT FK_SpaceBlockingReasons_ResolvedBy FOREIGN KEY (ResolvedByPersonId) REFERENCES dbo.People(PersonId),
    CONSTRAINT CK_SpaceBlockingReasons_Type CHECK (ReasonType IN (N'UnpaidCommission', N'ExpiredSubscription', N'UnpaidPreservation', N'AdministrativeSuspension')),
    CONSTRAINT CK_SpaceBlockingReasons_Status CHECK (Status IN (N'Active', N'Resolved', N'Waived')),
    CONSTRAINT CK_SpaceBlockingReasons_Reference CHECK
    (
        (ReasonType = N'UnpaidCommission' AND MonthlyCommissionStatementId IS NOT NULL AND TeacherSubscriptionId IS NULL AND SpacePreservationRecordId IS NULL) OR
        (ReasonType = N'ExpiredSubscription' AND MonthlyCommissionStatementId IS NULL AND TeacherSubscriptionId IS NOT NULL AND SpacePreservationRecordId IS NULL) OR
        (ReasonType = N'UnpaidPreservation' AND MonthlyCommissionStatementId IS NULL AND TeacherSubscriptionId IS NULL AND SpacePreservationRecordId IS NOT NULL) OR
        (ReasonType = N'AdministrativeSuspension' AND MonthlyCommissionStatementId IS NULL AND TeacherSubscriptionId IS NULL AND SpacePreservationRecordId IS NULL)
    ),
    CONSTRAINT CK_SpaceBlockingReasons_Resolved CHECK ((Status = N'Active' AND ResolvedAt IS NULL) OR (Status <> N'Active' AND ResolvedAt IS NOT NULL))
);

CREATE TABLE dbo.TeacherSpaceStatusHistory
(
    TeacherSpaceStatusHistoryId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TeacherSpaceStatusHistory PRIMARY KEY,
    TeacherSpaceId BIGINT NOT NULL,
    OldStatus NVARCHAR(20) NOT NULL,
    NewStatus NVARCHAR(20) NOT NULL,
    SpaceBlockingReasonId BIGINT NULL,
    ActorPersonId BIGINT NULL,
    ActorNameSnapshot NVARCHAR(200) NULL,
    ChangedAt DATETIME2(0) NOT NULL CONSTRAINT DF_TeacherSpaceStatusHistory_ChangedAt DEFAULT SYSUTCDATETIME(),
    Reason NVARCHAR(1000) NULL,
    CONSTRAINT FK_TeacherSpaceStatusHistory_Spaces FOREIGN KEY (TeacherSpaceId) REFERENCES dbo.TeacherSpaces(TeacherSpaceId),
    CONSTRAINT FK_TeacherSpaceStatusHistory_BlockReason FOREIGN KEY (SpaceBlockingReasonId) REFERENCES dbo.SpaceBlockingReasons(SpaceBlockingReasonId),
    CONSTRAINT FK_TeacherSpaceStatusHistory_Actor FOREIGN KEY (ActorPersonId) REFERENCES dbo.People(PersonId),
    CONSTRAINT CK_TeacherSpaceStatusHistory_OldStatus CHECK (OldStatus IN (N'Active', N'Inactive', N'Suspended', N'Deleted')),
    CONSTRAINT CK_TeacherSpaceStatusHistory_NewStatus CHECK (NewStatus IN (N'Active', N'Inactive', N'Suspended', N'Deleted')),
    CONSTRAINT CK_TeacherSpaceStatusHistory_Changed CHECK (OldStatus <> NewStatus)
);
GO

CREATE INDEX IX_SpaceBlockingReasons_Unresolved ON dbo.SpaceBlockingReasons(TeacherSpaceId, CreatedAt) WHERE Status = N'Active';
CREATE UNIQUE INDEX UX_SpaceBlockingReasons_ActiveCommission ON dbo.SpaceBlockingReasons(MonthlyCommissionStatementId) WHERE Status = N'Active' AND ReasonType = N'UnpaidCommission';
CREATE UNIQUE INDEX UX_SpaceBlockingReasons_ActiveSubscription ON dbo.SpaceBlockingReasons(TeacherSubscriptionId) WHERE Status = N'Active' AND ReasonType = N'ExpiredSubscription';
CREATE UNIQUE INDEX UX_SpaceBlockingReasons_ActivePreservation ON dbo.SpaceBlockingReasons(SpacePreservationRecordId) WHERE Status = N'Active' AND ReasonType = N'UnpaidPreservation';
CREATE INDEX IX_TeacherSpaceStatusHistory_SpaceTime ON dbo.TeacherSpaceStatusHistory(TeacherSpaceId, ChangedAt DESC);
GO

/* Seed the exactly twelve approved Egyptian school grades. */
INSERT INTO dbo.StudyYears (StudyYearId, Name, Stage, SequenceNo, NextStudyYearId)
VALUES
    (1, N'Primary 1', N'Primary', 1, NULL),
    (2, N'Primary 2', N'Primary', 2, NULL),
    (3, N'Primary 3', N'Primary', 3, NULL),
    (4, N'Primary 4', N'Primary', 4, NULL),
    (5, N'Primary 5', N'Primary', 5, NULL),
    (6, N'Primary 6', N'Primary', 6, NULL),
    (7, N'Preparatory 1', N'Preparatory', 7, NULL),
    (8, N'Preparatory 2', N'Preparatory', 8, NULL),
    (9, N'Preparatory 3', N'Preparatory', 9, NULL),
    (10, N'Secondary 1', N'Secondary', 10, NULL),
    (11, N'Secondary 2', N'Secondary', 11, NULL),
    (12, N'Secondary 3', N'Secondary', 12, NULL);

UPDATE dbo.StudyYears SET NextStudyYearId = 2 WHERE StudyYearId = 1;
UPDATE dbo.StudyYears SET NextStudyYearId = 3 WHERE StudyYearId = 2;
UPDATE dbo.StudyYears SET NextStudyYearId = 4 WHERE StudyYearId = 3;
UPDATE dbo.StudyYears SET NextStudyYearId = 5 WHERE StudyYearId = 4;
UPDATE dbo.StudyYears SET NextStudyYearId = 6 WHERE StudyYearId = 5;
UPDATE dbo.StudyYears SET NextStudyYearId = 7 WHERE StudyYearId = 6;
UPDATE dbo.StudyYears SET NextStudyYearId = 8 WHERE StudyYearId = 7;
UPDATE dbo.StudyYears SET NextStudyYearId = 9 WHERE StudyYearId = 8;
UPDATE dbo.StudyYears SET NextStudyYearId = 10 WHERE StudyYearId = 9;
UPDATE dbo.StudyYears SET NextStudyYearId = 11 WHERE StudyYearId = 10;
UPDATE dbo.StudyYears SET NextStudyYearId = 12 WHERE StudyYearId = 11;
GO

/* Verification queries: run after the creation script in SSMS. */
SELECT COUNT(*) AS StudyYearCount FROM dbo.StudyYears;
SELECT StudyYearId, Name, Stage, SequenceNo, NextStudyYearId FROM dbo.StudyYears ORDER BY SequenceNo;

SELECT
    s.name AS SchemaName,
    t.name AS TableName,
    fk.name AS ForeignKeyName,
    OBJECT_NAME(fk.referenced_object_id) AS ReferencedTable
FROM sys.foreign_keys AS fk
JOIN sys.tables AS t ON fk.parent_object_id = t.object_id
JOIN sys.schemas AS s ON t.schema_id = s.schema_id
ORDER BY t.name, fk.name;

SELECT name AS IndexName, OBJECT_NAME(object_id) AS TableName
FROM sys.indexes
WHERE index_id > 0 AND is_hypothetical = 0
ORDER BY TableName, IndexName;
GO
