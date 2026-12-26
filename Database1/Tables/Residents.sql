CREATE TABLE [dbo].[Residents]
(
    [ResidentId] INT IDENTITY(1,1) NOT NULL,
    [StudentId] INT NOT NULL,
    [BookingId] INT NULL,
    [RoomId] INT NOT NULL,
    [CheckInDate] DATE NOT NULL,
    [CheckOutDate] DATE NULL,
    [Status] NVARCHAR(30) NOT NULL DEFAULT 'Living',

    CONSTRAINT [PK_Residents]
        PRIMARY KEY ([ResidentId]),

    CONSTRAINT [FK_Residents_Students]
        FOREIGN KEY ([StudentId])
        REFERENCES [dbo].[Students]([StudentId]),

    CONSTRAINT [FK_Residents_Bookings]
        FOREIGN KEY ([BookingId])
        REFERENCES [dbo].[Bookings]([BookingId]),

    CONSTRAINT [FK_Residents_Rooms]
        FOREIGN KEY ([RoomId])
        REFERENCES [dbo].[Rooms]([RoomId]),

    CONSTRAINT [CK_Residents_Dates]
        CHECK (
            [CheckOutDate] IS NULL
            OR [CheckOutDate] >= [CheckInDate]
        ),

    CONSTRAINT [CK_Residents_Status]
        CHECK ([Status] IN ('Living', 'CheckedOut'))
);