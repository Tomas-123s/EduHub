/*
    EduHub - Seed V1 Roles and Permissions
    Idempotent script: safe to run multiple times against EduHub.
    Defines:
      - Global role: PlatformAdmin
      - TeacherSpace roles: Student, Assistant (Assistant starts with no default permissions)
      - TeacherSpace permissions (V1 keys used by ApiAccessHelper and controllers)
*/
USE EduHub;
GO

SET NOCOUNT ON;

-- 1. Roles
IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE Scope = N'Global' AND Name = N'PlatformAdmin')
    INSERT INTO dbo.Roles (Name, Scope, Description, IsActive)
    VALUES (N'PlatformAdmin', N'Global', N'Full platform administration role.', 1);

IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE Scope = N'TeacherSpace' AND Name = N'Student')
    INSERT INTO dbo.Roles (Name, Scope, Description, IsActive)
    VALUES (N'Student', N'TeacherSpace', N'Student member inside a TeacherSpace.', 1);

IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE Scope = N'TeacherSpace' AND Name = N'Assistant')
    INSERT INTO dbo.Roles (Name, Scope, Description, IsActive)
    VALUES (N'Assistant', N'TeacherSpace', N'Teaching assistant inside a TeacherSpace; permissions are assigned individually.', 1);

-- 2. TeacherSpace Permissions (V1)
DECLARE @Permissions TABLE
(
    PermissionKey NVARCHAR(150) NOT NULL,
    Scope         NVARCHAR(30)  NOT NULL,
    Description   NVARCHAR(500) NOT NULL
);

INSERT INTO @Permissions (PermissionKey, Scope, Description)
VALUES
    (N'courses.manage',     N'TeacherSpace', N'Create, edit, publish, soft-delete courses and manage target study years.'),
    (N'content.manage',     N'TeacherSpace', N'Create, edit, and publish course sections and lessons.'),
    (N'videos.manage',      N'TeacherSpace', N'Create video metadata, update processing status, and manage video deletion.'),
    (N'enrollments.manage', N'TeacherSpace', N'Manage student course enrollments (cancel or complete).'),
    (N'payments.review',    N'TeacherSpace', N'Confirm offline cash payments and review student course payment receipts.'),
    (N'discounts.manage',   N'TeacherSpace', N'Create, edit, toggle discounts and assign eligible courses.'),
    (N'assessments.manage', N'TeacherSpace', N'Create, edit, publish assessments and manage questions, options, and images.'),
    (N'assessments.grade',  N'TeacherSpace', N'View student attempts/answers and manually grade essay answers.'),
    (N'posts.manage',       N'TeacherSpace', N'Create, edit, delete, and view all posts in a TeacherSpace.'),
    (N'members.manage',     N'TeacherSpace', N'View, add, and end TeacherSpace memberships.');

INSERT INTO dbo.Permissions (PermissionKey, Scope, Description)
SELECT p.PermissionKey, p.Scope, p.Description
FROM @Permissions p
WHERE NOT EXISTS
(
    SELECT 1
    FROM dbo.Permissions existing
    WHERE existing.PermissionKey = p.PermissionKey
);

SELECT COUNT(*) AS TotalRoles FROM dbo.Roles;
SELECT COUNT(*) AS TotalPermissions FROM dbo.Permissions;
GO
