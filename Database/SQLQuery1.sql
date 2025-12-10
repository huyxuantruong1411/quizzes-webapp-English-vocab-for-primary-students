USE [VocabularyDB]
GO

-- 1. Thêm cột WrongCount vào FlashcardMastery để thống kê từ hay sai
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[FlashcardMastery]') AND name = 'WrongCount')
BEGIN
    ALTER TABLE [dbo].[FlashcardMastery] ADD [WrongCount] [int] NOT NULL DEFAULT 0;
END
GO

-- 2. Tạo bảng TestHistory để lưu lịch sử bài kiểm tra chi tiết
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[TestHistory]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[TestHistory](
    [Id] [int] IDENTITY(1,1) NOT NULL,
    [StudentId] [nvarchar](450) NOT NULL,
    [StudySetId] [int] NOT NULL,
    [Score] [int] NOT NULL,
    [TestDate] [datetime2](7) NOT NULL DEFAULT GETDATE(),
    [WrongTerms] [nvarchar](max) NULL, -- Lưu JSON danh sách các từ sai
    CONSTRAINT [PK_TestHistory] PRIMARY KEY CLUSTERED ([Id] ASC)
)
END
GO

-- 3. Tạo khóa ngoại cho TestHistory
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_TestHistory_AspNetUsers_StudentId]'))
BEGIN
    ALTER TABLE [dbo].[TestHistory] WITH CHECK ADD CONSTRAINT [FK_TestHistory_AspNetUsers_StudentId] FOREIGN KEY([StudentId])
    REFERENCES [dbo].[AspNetUsers] ([Id])
    ON DELETE CASCADE
END
GO

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_TestHistory_StudySets_StudySetId]'))
BEGIN
    ALTER TABLE [dbo].[TestHistory] WITH CHECK ADD CONSTRAINT [FK_TestHistory_StudySets_StudySetId] FOREIGN KEY([StudySetId])
    REFERENCES [dbo].[StudySets] ([Id])
    ON DELETE CASCADE
END
GO