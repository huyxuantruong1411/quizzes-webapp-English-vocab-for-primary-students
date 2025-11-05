/*
SCRIPT SEED.SQL ĐÃ SỬA LỖI - CHẠY TRONG 1 BATCH
*/

-- Seed Roles
INSERT INTO [dbo].[AspNetRoles] ([Id], [Name], [NormalizedName], [ConcurrencyStamp])
VALUES (NEWID(), 'Admin', 'ADMIN', NEWID()),
       (NEWID(), 'Teacher', 'TEACHER', NEWID()),
       (NEWID(), 'Student', 'STUDENT', NEWID());

-- Seed Admin User
DECLARE @AdminId NVARCHAR(450) = NEWID();
DECLARE @AdminRoleId NVARCHAR(450) = (SELECT [Id] FROM [dbo].[AspNetRoles] WHERE [Name] = 'Admin');

INSERT INTO [dbo].[AspNetUsers] 
    ([Id], [UserName], [NormalizedUserName], [Email], [NormalizedEmail], [EmailConfirmed], 
    [PasswordHash], [SecurityStamp], [ConcurrencyStamp], [PhoneNumberConfirmed], [TwoFactorEnabled], [LockoutEnabled], [AccessFailedCount], 
    [FullName], [ForcePasswordChange], [ClassId])
VALUES 
    (@AdminId, 'admin@example.com', 'ADMIN@EXAMPLE.COM', 'admin@example.com', 'ADMIN@EXAMPLE.COM', 1, 
    NULL, NEWID(), NEWID(), 0, 0, 1, 0, 
    'Administrator', 1, NULL);

INSERT INTO [dbo].[AspNetUserRoles] ([UserId], [RoleId])
VALUES (@AdminId, @AdminRoleId);

-- Sample Data: Teacher
DECLARE @TeacherId NVARCHAR(450) = NEWID();
DECLARE @TeacherRoleId NVARCHAR(450) = (SELECT [Id] FROM [dbo].[AspNetRoles] WHERE [Name] = 'Teacher');

INSERT INTO [dbo].[AspNetUsers] 
    ([Id], [UserName], [NormalizedUserName], [Email], [NormalizedEmail], [EmailConfirmed], 
    [PasswordHash], [SecurityStamp], [ConcurrencyStamp], [PhoneNumberConfirmed], [TwoFactorEnabled], [LockoutEnabled], [AccessFailedCount], 
    [FullName], [ForcePasswordChange], [ClassId])
VALUES 
    (@TeacherId, 'teacher@example.com', 'TEACHER@EXAMPLE.COM', 'teacher@example.com', 'TEACHER@EXAMPLE.COM', 1, 
    NULL, NEWID(), NEWID(), 0, 0, 1, 0, 
    'Sample Teacher', 1, NULL);

INSERT INTO [dbo].[AspNetUserRoles] ([UserId], [RoleId])
VALUES (@TeacherId, @TeacherRoleId);

-- Sample Data: Class
-- @TeacherId vẫn tồn tại vì không có 'GO' nào ở giữa
INSERT INTO [dbo].[Classes] ([ClassName], [Description], [TeacherId])
VALUES ('Class 1', 'Sample vocabulary class', @TeacherId);

DECLARE @ClassId INT = SCOPE_IDENTITY();

-- Sample Data: Students
DECLARE @Student1Id NVARCHAR(450) = NEWID();
DECLARE @Student2Id NVARCHAR(450) = NEWID();
DECLARE @StudentRoleId NVARCHAR(450) = (SELECT [Id] FROM [dbo].[AspNetRoles] WHERE [Name] = 'Student');

-- @ClassId vẫn tồn tại
INSERT INTO [dbo].[AspNetUsers] 
    ([Id], [UserName], [NormalizedUserName], [Email], [NormalizedEmail], [EmailConfirmed], 
    [PasswordHash], [SecurityStamp], [ConcurrencyStamp], [PhoneNumberConfirmed], [TwoFactorEnabled], [LockoutEnabled], [AccessFailedCount], 
    [FullName], [ForcePasswordChange], [ClassId])
VALUES 
    (@Student1Id, 'student1@example.com', 'STUDENT1@EXAMPLE.COM', 'student1@example.com', 'STUDENT1@EXAMPLE.COM', 1, 
    NULL, NEWID(), NEWID(), 0, 0, 1, 0, 
    'Student One', 1, @ClassId),
    
    (@Student2Id, 'student2@example.com', 'STUDENT2@EXAMPLE.COM', 'student2@example.com', 'STUDENT2@EXAMPLE.COM', 1, 
    NULL, NEWID(), NEWID(), 0, 0, 1, 0, 
    'Student Two', 1, @ClassId);

INSERT INTO [dbo].[AspNetUserRoles] ([UserId], [RoleId])
VALUES (@Student1Id, @StudentRoleId),
       (@Student2Id, @StudentRoleId);

-- Sample Data: Study Set
-- @TeacherId vẫn tồn tại
INSERT INTO [dbo].[StudySets] ([Title], [CreatorId])
VALUES ('Sample Vocabulary Set', @TeacherId);

DECLARE @StudySetId INT = SCOPE_IDENTITY();

-- Sample Data: Flashcards
-- @StudySetId vẫn tồn tại
INSERT INTO [dbo].[Flashcards] ([Term], [Definition], [StudySetId])
VALUES ('Hello', 'Xin chào', @StudySetId),
       ('World', 'Thế giới', @StudySetId);
GO -- Bạn có thể giữ 1 lệnh GO ở cuối cùng