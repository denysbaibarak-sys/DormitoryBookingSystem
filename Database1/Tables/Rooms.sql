CREATE TABLE [dbo].[Rooms]
(
    [RoomId] INT IDENTITY(1,1) NOT NULL,
    [DormitoryId] INT NOT NULL,
    [RoomNumber] NVARCHAR(10) NOT NULL,
    [Floor] INT NOT NULL,
    [Capacity] INT NOT NULL,
    [RoomType] NVARCHAR(30) NOT NULL,
    [MonthlyPrice] DECIMAL(10,2) NOT NULL,
    [Description] NVARCHAR(500) NULL,
    [ImagePath] NVARCHAR(500) NULL,

    CONSTRAINT [PK_Rooms]
        PRIMARY KEY ([RoomId]),

    CONSTRAINT [FK_Rooms_Dormitories]
        FOREIGN KEY ([DormitoryId])
        REFERENCES [dbo].[Dormitories]([DormitoryId]),

    CONSTRAINT [UQ_Rooms_Dormitory_RoomNumber]
        UNIQUE ([DormitoryId], [RoomNumber]),

    CONSTRAINT [CK_Rooms_Capacity]
        CHECK ([Capacity] > 0),

    CONSTRAINT [CK_Rooms_Floor]
        CHECK ([Floor] > 0),

    CONSTRAINT [CK_Rooms_MonthlyPrice]
        CHECK ([MonthlyPrice] >= 0)
);