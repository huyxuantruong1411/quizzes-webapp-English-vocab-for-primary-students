-- ===================================
-- Soft Delete Implementation
-- Adds IsDeleted column to key tables
-- ===================================

BEGIN TRANSACTION;

-- Add IsDeleted to AspNetUsers
IF NOT EXISTS (SELECT * FROM sys.columns 
               WHERE object_id = OBJECT_ID(N'AspNetUsers') 
               AND name = 'IsDeleted')
BEGIN
    ALTER TABLE AspNetUsers
    ADD IsDeleted BIT NOT NULL DEFAULT 0;
    
    CREATE INDEX IX_AspNetUsers_IsDeleted 
    ON AspNetUsers(IsDeleted);
END;

-- Add IsDeleted to Classes
IF NOT EXISTS (SELECT * FROM sys.columns 
               WHERE object_id = OBJECT_ID(N'Classes') 
               AND name = 'IsDeleted')
BEGIN
    ALTER TABLE Classes
    ADD IsDeleted BIT NOT NULL DEFAULT 0;
    
    CREATE INDEX IX_Classes_IsDeleted 
    ON Classes(IsDeleted);
END;

-- Add IsDeleted to StudySets
IF NOT EXISTS (SELECT * FROM sys.columns 
               WHERE object_id = OBJECT_ID(N'StudySets') 
               AND name = 'IsDeleted')
BEGIN
    ALTER TABLE StudySets
    ADD IsDeleted BIT NOT NULL DEFAULT 0;
    
    CREATE INDEX IX_StudySets_IsDeleted 
    ON StudySets(IsDeleted);
END;

-- Add IsDeleted to Flashcards
IF NOT EXISTS (SELECT * FROM sys.columns 
               WHERE object_id = OBJECT_ID(N'Flashcards') 
               AND name = 'IsDeleted')
BEGIN
    ALTER TABLE Flashcards
    ADD IsDeleted BIT NOT NULL DEFAULT 0;
    
    CREATE INDEX IX_Flashcards_IsDeleted 
    ON Flashcards(IsDeleted);
END;

-- Add DeletedAt timestamp for audit purposes
IF NOT EXISTS (SELECT * FROM sys.columns 
               WHERE object_id = OBJECT_ID(N'AspNetUsers') 
               AND name = 'DeletedAt')
BEGIN
    ALTER TABLE AspNetUsers
    ADD DeletedAt DATETIME2(7) NULL;
END;

IF NOT EXISTS (SELECT * FROM sys.columns 
               WHERE object_id = OBJECT_ID(N'Classes') 
               AND name = 'DeletedAt')
BEGIN
    ALTER TABLE Classes
    ADD DeletedAt DATETIME2(7) NULL;
END;

IF NOT EXISTS (SELECT * FROM sys.columns 
               WHERE object_id = OBJECT_ID(N'StudySets') 
               AND name = 'DeletedAt')
BEGIN
    ALTER TABLE StudySets
    ADD DeletedAt DATETIME2(7) NULL;
END;

IF NOT EXISTS (SELECT * FROM sys.columns 
               WHERE object_id = OBJECT_ID(N'Flashcards') 
               AND name = 'DeletedAt')
BEGIN
    ALTER TABLE Flashcards
    ADD DeletedAt DATETIME2(7) NULL;
END;

COMMIT TRANSACTION;
GO

PRINT 'Soft Delete columns added successfully!';