/*
===========================================================
== SCRIPT DỌN DẸP (CLEANUP SCRIPT) ==
Chạy phần này trước để đảm bảo reset các bảng an toàn
===========================================================
*/

-- 1. XÓA CÁC KHÓA NGOẠI (FOREIGN KEYS) VÀ RÀNG BUỘC (CONSTRAINTS)
-- Phải xóa các ràng buộc trước khi xóa bảng
-- (Sử dụng cú pháp IF EXISTS để script không bị lỗi nếu chạy lần đầu)

-- Ràng buộc trên bảng AspNetUserRoles
ALTER TABLE [dbo].[AspNetUserRoles] DROP CONSTRAINT IF EXISTS [FK_AspNetUserRoles_AspNetRoles_RoleId];
ALTER TABLE [dbo].[AspNetUserRoles] DROP CONSTRAINT IF EXISTS [FK_AspNetUserRoles_AspNetUsers_UserId];
GO

-- Ràng buộc trên bảng AspNetUserClaims
ALTER TABLE [dbo].[AspNetUserClaims] DROP CONSTRAINT IF EXISTS [FK_AspNetUserClaims_AspNetUsers_UserId];
GO

-- Ràng buộc trên bảng AspNetRoleClaims
ALTER TABLE [dbo].[AspNetRoleClaims] DROP CONSTRAINT IF EXISTS [FK_AspNetRoleClaims_AspNetRoles_RoleId];
GO

-- Ràng buộc trên bảng AspNetUserLogins
ALTER TABLE [dbo].[AspNetUserLogins] DROP CONSTRAINT IF EXISTS [FK_AspNetUserLogins_AspNetUsers_UserId];
GO

-- Ràng buộc trên bảng AspNetUserTokens
ALTER TABLE [dbo].[AspNetUserTokens] DROP CONSTRAINT IF EXISTS [FK_AspNetUserTokens_AspNetUsers_UserId];
GO

-- Ràng buộc trên bảng AspNetUsers
ALTER TABLE [dbo].[AspNetUsers] DROP CONSTRAINT IF EXISTS [FK_AspNetUsers_Classes_ClassId];
GO

-- Ràng buộc trên bảng Classes
ALTER TABLE [dbo].[Classes] DROP CONSTRAINT IF EXISTS [FK_Classes_AspNetUsers_TeacherId];
GO

-- Ràng buộc trên bảng StudySets
ALTER TABLE [dbo].[StudySets] DROP CONSTRAINT IF EXISTS [FK_StudySets_AspNetUsers_CreatorId];
GO

-- Ràng buộc trên bảng Flashcards
ALTER TABLE [dbo].[Flashcards] DROP CONSTRAINT IF EXISTS [FK_Flashcards_StudySets_StudySetId];
GO

-- Ràng buộc trên bảng StudentProgress
ALTER TABLE [dbo].[StudentProgress] DROP CONSTRAINT IF EXISTS [FK_StudentProgress_AspNetUsers_StudentId];
ALTER TABLE [dbo].[StudentProgress] DROP CONSTRAINT IF EXISTS [FK_StudentProgress_StudySets_StudySetId];
ALTER TABLE [dbo].[StudentProgress] DROP CONSTRAINT IF EXISTS [UQ_StudentProgress_StudentId_StudySetId];
GO

-- Ràng buộc trên bảng FlashcardMastery
ALTER TABLE [dbo].[FlashcardMastery] DROP CONSTRAINT IF EXISTS [FK_FlashcardMastery_AspNetUsers_StudentId];
ALTER TABLE [dbo].[FlashcardMastery] DROP CONSTRAINT IF EXISTS [FK_FlashcardMastery_Flashcards_FlashcardId];
ALTER TABLE [dbo].[FlashcardMastery] DROP CONSTRAINT IF EXISTS [UQ_FlashcardMastery_StudentId_FlashcardId];
GO

-- 2. XÓA CÁC BẢNG (TABLES)
-- Bây giờ các bảng đã an toàn để xóa
DROP TABLE IF EXISTS [dbo].[FlashcardMastery];
DROP TABLE IF EXISTS [dbo].[StudentProgress];
DROP TABLE IF EXISTS [dbo].[Flashcards];
DROP TABLE IF EXISTS [dbo].[StudySets];
DROP TABLE IF EXISTS [dbo].[Classes];
DROP TABLE IF EXISTS [dbo].[AspNetUserTokens];
DROP TABLE IF EXISTS [dbo].[AspNetUserRoles];
DROP TABLE IF EXISTS [dbo].[AspNetUserLogins];
DROP TABLE IF EXISTS [dbo].[AspNetUserClaims];
DROP TABLE IF EXISTS [dbo].[AspNetRoleClaims];
DROP TABLE IF EXISTS [dbo].[AspNetUsers];
DROP TABLE IF EXISTS [dbo].[AspNetRoles];
GO

/*
===========================================================
== KẾT THÚC SCRIPT DỌN DẸP ==
Bây giờ, dán script CREATE TABLE của bạn vào bên dưới
===========================================================
*/

-- Full Identity Tables
CREATE TABLE [dbo].[AspNetRoles](
    [Id] [nvarchar](450) NOT NULL,
    [Name] [nvarchar](256) NULL,
    [NormalizedName] [nvarchar](256) NULL,
    [ConcurrencyStamp] [nvarchar](max) NULL,
 CONSTRAINT [PK_AspNetRoles] PRIMARY KEY CLUSTERED 
(
    [Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO

CREATE TABLE [dbo].[AspNetUsers](
    [Id] [nvarchar](450) NOT NULL,
    [UserName] [nvarchar](256) NULL,
    [NormalizedUserName] [nvarchar](256) NULL,
    [Email] [nvarchar](256) NULL,
    [NormalizedEmail] [nvarchar](256) NULL,
    [EmailConfirmed] [bit] NOT NULL,
    [PasswordHash] [nvarchar](max) NULL,
    [SecurityStamp] [nvarchar](max) NULL,
    [ConcurrencyStamp] [nvarchar](max) NULL,
    [PhoneNumber] [nvarchar](max) NULL,
    [PhoneNumberConfirmed] [bit] NOT NULL,
    [TwoFactorEnabled] [bit] NOT NULL,
    [LockoutEnd] [datetimeoffset](7) NULL,
    [LockoutEnabled] [bit] NOT NULL,
    [AccessFailedCount] [int] NOT NULL,
 CONSTRAINT [PK_AspNetUsers] PRIMARY KEY CLUSTERED 
(
    [Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO

-- Extend AspNetUsers
ALTER TABLE [dbo].[AspNetUsers] ADD [FullName] [nvarchar](100) NULL;
ALTER TABLE [dbo].[AspNetUsers] ADD [ClassId] [int] NULL;
ALTER TABLE [dbo].[AspNetUsers] ADD [ForcePasswordChange] [bit] NOT NULL DEFAULT (1);

CREATE TABLE [dbo].[AspNetUserRoles](
    [UserId] [nvarchar](450) NOT NULL,
    [RoleId] [nvarchar](450) NOT NULL,
 CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY CLUSTERED 
(
    [UserId] ASC,
    [RoleId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO

CREATE TABLE [dbo].[AspNetUserClaims](
    [Id] [int] IDENTITY(1,1) NOT NULL,
    [UserId] [nvarchar](450) NOT NULL,
    [ClaimType] [nvarchar](max) NULL,
    [ClaimValue] [nvarchar](max) NULL,
 CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY CLUSTERED 
(
    [Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO

CREATE TABLE [dbo].[AspNetRoleClaims](
    [Id] [int] IDENTITY(1,1) NOT NULL,
    [RoleId] [nvarchar](450) NOT NULL,
    [ClaimType] [nvarchar](max) NULL,
    [ClaimValue] [nvarchar](max) NULL,
 CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY CLUSTERED 
(
    [Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO

CREATE TABLE [dbo].[AspNetUserLogins](
    [LoginProvider] [nvarchar](450) NOT NULL,
    [ProviderKey] [nvarchar](450) NOT NULL,
    [ProviderDisplayName] [nvarchar](max) NULL,
    [UserId] [nvarchar](450) NOT NULL,
 CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY CLUSTERED 
(
    [LoginProvider] ASC,
    [ProviderKey] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO

CREATE TABLE [dbo].[AspNetUserTokens](
    [UserId] [nvarchar](450) NOT NULL,
    [LoginProvider] [nvarchar](450) NOT NULL,
    [Name] [nvarchar](450) NOT NULL,
    [Value] [nvarchar](max) NULL,
 CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY CLUSTERED 
(
    [UserId] ASC,
    [LoginProvider] ASC,
    [Name] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO

-- Custom Tables (giữ nguyên từ script cũ, đã sửa TEXTIMAGE_ON)
CREATE TABLE [dbo].[Classes](
    [Id] [int] IDENTITY(1,1) NOT NULL,
    [ClassName] [nvarchar](100) NOT NULL,
    [Description] [nvarchar](500) NULL,
    [TeacherId] [nvarchar](450) NULL,
 CONSTRAINT [PK_Classes] PRIMARY KEY CLUSTERED 
(
    [Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO

CREATE TABLE [dbo].[StudySets](
    [Id] [int] IDENTITY(1,1) NOT NULL,
    [Title] [nvarchar](150) NOT NULL,
    [CreatorId] [nvarchar](450) NOT NULL,
 CONSTRAINT [PK_StudySets] PRIMARY KEY CLUSTERED 
(
    [Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO

CREATE TABLE [dbo].[Flashcards](
    [Id] [int] IDENTITY(1,1) NOT NULL,
    [Term] [nvarchar](255) NOT NULL,
    [Definition] [nvarchar](500) NOT NULL,
    [StudySetId] [int] NOT NULL,
 CONSTRAINT [PK_Flashcards] PRIMARY KEY CLUSTERED 
(
    [Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO

CREATE TABLE [dbo].[StudentProgress](
    [Id] [int] IDENTITY(1,1) NOT NULL,
    [StudentId] [nvarchar](450) NOT NULL,
    [StudySetId] [int] NOT NULL,
    [MasteryPercentage] [float] NOT NULL DEFAULT ((0.0)),
    [LastStudied] [datetime2](7) NOT NULL DEFAULT (GETDATE()),
    [LastTestScore] [int] NULL,
 CONSTRAINT [PK_StudentProgress] PRIMARY KEY CLUSTERED 
(
    [Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO

CREATE TABLE [dbo].[FlashcardMastery](
    [Id] [int] IDENTITY(1,1) NOT NULL,
    [StudentId] [nvarchar](450) NOT NULL,
    [FlashcardId] [int] NOT NULL,
    [MasteryState] [int] NOT NULL DEFAULT ((0)),
    [CorrectStreak] [int] NOT NULL DEFAULT ((0)),
    [LastReviewed] [datetime2](7) NOT NULL DEFAULT (GETDATE()),
 CONSTRAINT [PK_FlashcardMastery] PRIMARY KEY CLUSTERED 
(
    [Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO

-- Foreign Keys and Constraints
ALTER TABLE [dbo].[AspNetUserRoles]  WITH CHECK ADD  CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY([RoleId])
REFERENCES [dbo].[AspNetRoles] ([Id])
ON DELETE CASCADE
GO

ALTER TABLE [dbo].[AspNetUserRoles] CHECK CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId]
GO

ALTER TABLE [dbo].[AspNetUserRoles]  WITH CHECK ADD  CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY([UserId])
REFERENCES [dbo].[AspNetUsers] ([Id])
ON DELETE CASCADE
GO

ALTER TABLE [dbo].[AspNetUserRoles] CHECK CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId]
GO

ALTER TABLE [dbo].[AspNetUserClaims]  WITH CHECK ADD  CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY([UserId])
REFERENCES [dbo].[AspNetUsers] ([Id])
ON DELETE CASCADE
GO

ALTER TABLE [dbo].[AspNetUserClaims] CHECK CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId]
GO

ALTER TABLE [dbo].[AspNetRoleClaims]  WITH CHECK ADD  CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY([RoleId])
REFERENCES [dbo].[AspNetRoles] ([Id])
ON DELETE CASCADE
GO

ALTER TABLE [dbo].[AspNetRoleClaims] CHECK CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId]
GO

ALTER TABLE [dbo].[AspNetUserLogins]  WITH CHECK ADD  CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY([UserId])
REFERENCES [dbo].[AspNetUsers] ([Id])
ON DELETE CASCADE
GO

ALTER TABLE [dbo].[AspNetUserLogins] CHECK CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId]
GO

ALTER TABLE [dbo].[AspNetUserTokens]  WITH CHECK ADD  CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY([UserId])
REFERENCES [dbo].[AspNetUsers] ([Id])
ON DELETE CASCADE
GO

ALTER TABLE [dbo].[AspNetUserTokens] CHECK CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId]
GO

ALTER TABLE [dbo].[AspNetUsers]  WITH CHECK ADD  CONSTRAINT [FK_AspNetUsers_Classes_ClassId] FOREIGN KEY([ClassId])
REFERENCES [dbo].[Classes] ([Id])
ON DELETE SET NULL
GO

ALTER TABLE [dbo].[AspNetUsers] CHECK CONSTRAINT [FK_AspNetUsers_Classes_ClassId]
GO

ALTER TABLE [dbo].[Classes]  WITH CHECK ADD  CONSTRAINT [FK_Classes_AspNetUsers_TeacherId] FOREIGN KEY([TeacherId])
REFERENCES [dbo].[AspNetUsers] ([Id])
ON DELETE SET NULL  -- When Teacher deleted, set TeacherId to NULL; app handles reassignment
GO

ALTER TABLE [dbo].[Classes] CHECK CONSTRAINT [FK_Classes_AspNetUsers_TeacherId]
GO

ALTER TABLE [dbo].[StudySets]  WITH CHECK ADD  CONSTRAINT [FK_StudySets_AspNetUsers_CreatorId] FOREIGN KEY([CreatorId])
REFERENCES [dbo].[AspNetUsers] ([Id])
ON DELETE NO ACTION  -- Prevent deletion if active; app transfers ownership
GO

ALTER TABLE [dbo].[StudySets] CHECK CONSTRAINT [FK_StudySets_AspNetUsers_CreatorId]
GO

ALTER TABLE [dbo].[Flashcards]  WITH CHECK ADD  CONSTRAINT [FK_Flashcards_StudySets_StudySetId] FOREIGN KEY([StudySetId])
REFERENCES [dbo].[StudySets] ([Id])
ON DELETE CASCADE
GO

ALTER TABLE [dbo].[Flashcards] CHECK CONSTRAINT [FK_Flashcards_StudySets_StudySetId]
GO

ALTER TABLE [dbo].[StudentProgress]  WITH CHECK ADD  CONSTRAINT [FK_StudentProgress_AspNetUsers_StudentId] FOREIGN KEY([StudentId])
REFERENCES [dbo].[AspNetUsers] ([Id])
ON DELETE CASCADE
GO

ALTER TABLE [dbo].[StudentProgress] CHECK CONSTRAINT [FK_StudentProgress_AspNetUsers_StudentId]
GO

ALTER TABLE [dbo].[StudentProgress]  WITH CHECK ADD  CONSTRAINT [FK_StudentProgress_StudySets_StudySetId] FOREIGN KEY([StudySetId])
REFERENCES [dbo].[StudySets] ([Id])
ON DELETE CASCADE
GO

ALTER TABLE [dbo].[StudentProgress] CHECK CONSTRAINT [FK_StudentProgress_StudySets_StudySetId]
GO

ALTER TABLE [dbo].[StudentProgress] ADD CONSTRAINT [UQ_StudentProgress_StudentId_StudySetId] UNIQUE ([StudentId], [StudySetId])
GO

ALTER TABLE [dbo].[FlashcardMastery]  WITH CHECK ADD  CONSTRAINT [FK_FlashcardMastery_AspNetUsers_StudentId] FOREIGN KEY([StudentId])
REFERENCES [dbo].[AspNetUsers] ([Id])
ON DELETE CASCADE
GO

ALTER TABLE [dbo].[FlashcardMastery] CHECK CONSTRAINT [FK_FlashcardMastery_AspNetUsers_StudentId]
GO

ALTER TABLE [dbo].[FlashcardMastery]  WITH CHECK ADD  CONSTRAINT [FK_FlashcardMastery_Flashcards_FlashcardId] FOREIGN KEY([FlashcardId])
REFERENCES [dbo].[Flashcards] ([Id])
ON DELETE CASCADE
GO

ALTER TABLE [dbo].[FlashcardMastery] CHECK CONSTRAINT [FK_FlashcardMastery_Flashcards_FlashcardId]
GO

ALTER TABLE [dbo].[FlashcardMastery] ADD CONSTRAINT [UQ_FlashcardMastery_StudentId_FlashcardId] UNIQUE ([StudentId], [FlashcardId])
GO

-- Indices for performance

CREATE NONCLUSTERED INDEX [IX_AspNetUsers_ClassId] ON [dbo].[AspNetUsers]
(
    [ClassId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO

CREATE NONCLUSTERED INDEX [IX_AspNetUsers_Email] ON [dbo].[AspNetUsers]
(
    [Email] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO

CREATE NONCLUSTERED INDEX [IX_Classes_TeacherId] ON [dbo].[Classes]
(
    [TeacherId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO

CREATE NONCLUSTERED INDEX [IX_StudySets_CreatorId] ON [dbo].[StudySets]
(
    [CreatorId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO

CREATE NONCLUSTERED INDEX [IX_Flashcards_StudySetId] ON [dbo].[Flashcards]
(
    [StudySetId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO

CREATE NONCLUSTERED INDEX [IX_StudentProgress_StudentId] ON [dbo].[StudentProgress]
(
    [StudentId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO

CREATE NONCLUSTERED INDEX [IX_StudentProgress_StudySetId] ON [dbo].[StudentProgress]
(
    [StudySetId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO

CREATE NONCLUSTERED INDEX [IX_FlashcardMastery_StudentId] ON [dbo].[FlashcardMastery]
(
    [StudentId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO

CREATE NONCLUSTERED INDEX [IX_FlashcardMastery_FlashcardId] ON [dbo].[FlashcardMastery]
(
    [FlashcardId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO