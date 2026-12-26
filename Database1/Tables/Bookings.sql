CREATE TABLE [dbo].[Bookings]
(
    [BookingId] INT IDENTITY(1,1) NOT NULL,
    [ApplicationId] INT NOT NULL,
    [RoomId] INT NOT NULL,
    [StartDate] DATE NOT NULL,
    [EndDate] DATE NOT NULL,
    [BookingDate] DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    [Status] NVARCHAR(20) NOT NULL DEFAULT 'Active',

    CONSTRAINT [PK_Bookings]
        PRIMARY KEY ([BookingId]),

    CONSTRAINT [FK_Bookings_Applications]
        FOREIGN KEY ([ApplicationId])
        REFERENCES [dbo].[Applications]([ApplicationId]),

    CONSTRAINT [FK_Bookings_Rooms]
        FOREIGN KEY ([RoomId])
        REFERENCES [dbo].[Rooms]([RoomId]),

    CONSTRAINT [UQ_Bookings_ApplicationId]
        UNIQUE ([ApplicationId]),

    CONSTRAINT [CK_Bookings_Dates]
        CHECK ([EndDate] > [StartDate]),

    CONSTRAINT [CK_Bookings_Status]
        CHECK ([Status] IN ('Active', 'Cancelled', 'Completed'))
);