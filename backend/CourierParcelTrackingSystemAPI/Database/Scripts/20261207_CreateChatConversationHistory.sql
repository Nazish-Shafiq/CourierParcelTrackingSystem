IF OBJECT_ID(N'dbo.ChatConversations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ChatConversations
    (
        ConversationId INT IDENTITY(1,1) NOT NULL,
        UserId INT NOT NULL,
        Title NVARCHAR(200) NULL,
        CreatedAt DATETIME2(0) NOT NULL
            CONSTRAINT DF_ChatConversations_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt DATETIME2(0) NULL,
        LastMessageAt DATETIME2(0) NULL,
        IsActive BIT NOT NULL
            CONSTRAINT DF_ChatConversations_IsActive DEFAULT (1),
        IsDeleted BIT NOT NULL
            CONSTRAINT DF_ChatConversations_IsDeleted DEFAULT (0),
        CONSTRAINT PK_ChatConversations
            PRIMARY KEY CLUSTERED (ConversationId),
        CONSTRAINT FK_ChatConversations_Users
            FOREIGN KEY (UserId) REFERENCES dbo.Users (UserId)
            ON DELETE NO ACTION
    );
END;
GO

IF OBJECT_ID(N'dbo.ChatMessages', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ChatMessages
    (
        MessageId INT IDENTITY(1,1) NOT NULL,
        ConversationId INT NOT NULL,
        Role NVARCHAR(20) NOT NULL,
        Content NVARCHAR(MAX) NOT NULL,
        CreatedAt DATETIME2(0) NOT NULL
            CONSTRAINT DF_ChatMessages_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_ChatMessages
            PRIMARY KEY CLUSTERED (MessageId),
        CONSTRAINT FK_ChatMessages_ChatConversations
            FOREIGN KEY (ConversationId)
            REFERENCES dbo.ChatConversations (ConversationId)
            ON DELETE NO ACTION,
        CONSTRAINT CK_ChatMessages_Role
            CHECK (Role IN (N'user', N'assistant'))
    );
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.ChatConversations')
      AND name = N'IX_ChatConversations_User_Status_LastMessage'
)
BEGIN
    CREATE INDEX IX_ChatConversations_User_Status_LastMessage
        ON dbo.ChatConversations
        (
            UserId ASC,
            IsDeleted ASC,
            IsActive ASC,
            LastMessageAt DESC,
            CreatedAt DESC
        )
        INCLUDE (Title);
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.ChatMessages')
      AND name = N'IX_ChatMessages_Conversation_Created'
)
BEGIN
    CREATE INDEX IX_ChatMessages_Conversation_Created
        ON dbo.ChatMessages
        (
            ConversationId ASC,
            CreatedAt DESC,
            MessageId DESC
        );
END;
GO
