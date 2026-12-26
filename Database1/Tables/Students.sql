CREATE TABLE [dbo].[Students]
(
    [StudentId] INT IDENTITY(1,1) NOT NULL,
    [UserId] INT NOT NULL,
    [StudentCardNumber] NVARCHAR(30) NOT NULL,
    [GroupName] NVARCHAR(30) NOT NULL,
    [Faculty] NVARCHAR(100) NOT NULL,

    CONSTRAINT [PK_Students]
        PRIMARY KEY ([StudentId]),

    CONSTRAINT [UQ_Students_UserId]
        UNIQUE ([UserId]),

    CONSTRAINT [UQ_Students_CardNumber]
        UNIQUE ([StudentCardNumber]),

    CONSTRAINT [FK_Students_Users]
        FOREIGN KEY ([UserId])
        REFERENCES [dbo].[Users]([UserId])
);