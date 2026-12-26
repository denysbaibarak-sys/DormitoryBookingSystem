CREATE TABLE [dbo].[Applications]
(
    [ApplicationId] INT IDENTITY(1,1) NOT NULL,
    [StudentId] INT NOT NULL,
    [RoomId] INT NOT NULL,
    [DesiredStartDate] DATE NOT NULL,
    [DesiredEndDate] DATE NOT NULL,
    [ApplicationDate] DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    [Status] NVARCHAR(20) NOT NULL DEFAULT 'Pending',
    [Comment] NVARCHAR(500) NULL,

    CONSTRAINT [PK_Applications]
        PRIMARY KEY ([ApplicationId]),

    CONSTRAINT [FK_Applications_Students]
        FOREIGN KEY ([StudentId])
        REFERENCES [dbo].[Students]([StudentId]),

    CONSTRAINT [FK_Applications_Rooms]
        FOREIGN KEY ([RoomId])
        REFERENCES [dbo].[Rooms]([RoomId]),

    CONSTRAINT [CK_Applications_Dates]
        CHECK ([DesiredEndDate] > [DesiredStartDate]),

    CONSTRAINT [CK_Applications_Status]
        CHECK ([Status] IN ('Pending', 'Approved', 'Rejected'))
);