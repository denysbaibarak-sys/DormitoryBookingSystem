CREATE TABLE [dbo].[Users]
(
    [UserId] INT IDENTITY(1,1) NOT NULL,
    [FirstName] NVARCHAR(50) NOT NULL,
    [LastName] NVARCHAR(50) NOT NULL,
    [MiddleName] NVARCHAR(50) NULL,
    [Email] NVARCHAR(100) NOT NULL,
    [Phone] NVARCHAR(20) NULL,
    [Username] NVARCHAR(50) NOT NULL,
    [PasswordHash] NVARCHAR(255) NOT NULL,
    [RoleId] INT NOT NULL,
    [IsActive] BIT NOT NULL DEFAULT 1,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSDATETIME(),

    CONSTRAINT [PK_Users]
        PRIMARY KEY ([UserId]),

    CONSTRAINT [UQ_Users_Email]
        UNIQUE ([Email]),

    CONSTRAINT [UQ_Users_Username]
        UNIQUE ([Username]),

    CONSTRAINT [FK_Users_Roles]
        FOREIGN KEY ([RoleId])
        REFERENCES [dbo].[Roles]([RoleId])
);