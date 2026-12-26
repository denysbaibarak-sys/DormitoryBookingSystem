CREATE TABLE [dbo].[Dormitories]
(
    [DormitoryId] INT IDENTITY(1,1) NOT NULL,
    [Name] NVARCHAR(100) NOT NULL,
    [Address] NVARCHAR(200) NOT NULL,
    [Description] NVARCHAR(500) NULL,
    [TotalFloors] INT NOT NULL,
    [Phone] NVARCHAR(20) NULL,
    [ImagePath] NVARCHAR(500) NULL,

    CONSTRAINT [PK_Dormitories]
        PRIMARY KEY ([DormitoryId]),

    CONSTRAINT [CK_Dormitories_TotalFloors]
        CHECK ([TotalFloors] > 0)
);