USE VelsoirLeGoutDB;
GO

CREATE TABLE Roles
(
    RoleId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Roles PRIMARY KEY,
    Name NVARCHAR(50) NOT NULL CONSTRAINT UQ_Roles_Name UNIQUE
);
GO

CREATE TABLE Users
(
    UserId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
    FullName NVARCHAR(150) NOT NULL,
    Email NVARCHAR(150) NOT NULL CONSTRAINT UQ_Users_Email UNIQUE,
    PasswordHash NVARCHAR(255) NOT NULL,
    Phone NVARCHAR(30) NULL,
    RoleId INT NOT NULL,
    CreatedAt DATETIME NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT GETDATE(),
    IsActive BIT NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT 1,

    Address NVARCHAR(300) NULL,
    Latitude DECIMAL(10,7) NULL,
    Longitude DECIMAL(10,7) NULL,
    MaxDistanceKm DECIMAL(10,2) NULL CONSTRAINT DF_Users_MaxDistanceKm DEFAULT 50.00,

    CONSTRAINT FK_Users_Roles FOREIGN KEY (RoleId)
        REFERENCES Roles(RoleId)
);
GO

CREATE TABLE CatererProfiles
(
    CatererProfileId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CatererProfiles PRIMARY KEY,
    UserId INT NOT NULL CONSTRAINT UQ_CatererProfiles_UserId UNIQUE,
    BrandName NVARCHAR(150) NOT NULL,
    Description NVARCHAR(500) NULL,
    Address NVARCHAR(300) NULL,
    Latitude DECIMAL(10,7) NULL,
    Longitude DECIMAL(10,7) NULL,
    ProfileImagePath NVARCHAR(500) NULL,
    IsApproved BIT NOT NULL CONSTRAINT DF_CatererProfiles_IsApproved DEFAULT 1,

    CONSTRAINT FK_CatererProfiles_Users FOREIGN KEY (UserId)
        REFERENCES Users(UserId)
);
GO

CREATE TABLE MenuItems
(
    MenuItemId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MenuItems PRIMARY KEY,
    CatererProfileId INT NOT NULL,
    Name NVARCHAR(150) NOT NULL,
    Description NVARCHAR(1000) NULL,
    BasePrice DECIMAL(10,2) NOT NULL,
    MinimumOrderQuantity INT NOT NULL CONSTRAINT DF_MenuItems_MinimumOrderQuantity DEFAULT 15,
    ImagePath NVARCHAR(500) NOT NULL,
    IsAvailable BIT NOT NULL CONSTRAINT DF_MenuItems_IsAvailable DEFAULT 1,
    CreatedAt DATETIME NOT NULL CONSTRAINT DF_MenuItems_CreatedAt DEFAULT GETDATE(),
    UpdatedAt DATETIME NULL,

    CONSTRAINT FK_MenuItems_CatererProfiles FOREIGN KEY (CatererProfileId)
        REFERENCES CatererProfiles(CatererProfileId),

    CONSTRAINT CK_MenuItems_BasePrice CHECK (BasePrice > 0),
    CONSTRAINT CK_MenuItems_MinimumOrderQuantity CHECK (MinimumOrderQuantity >= 1)
);
GO

CREATE TABLE CustomizationGroups
(
    CustomizationGroupId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CustomizationGroups PRIMARY KEY,
    MenuItemId INT NOT NULL,
    GroupName NVARCHAR(150) NOT NULL,
    SelectionType NVARCHAR(20) NOT NULL,
    IsRequired BIT NOT NULL CONSTRAINT DF_CustomizationGroups_IsRequired DEFAULT 0,
    MinSelection INT NOT NULL CONSTRAINT DF_CustomizationGroups_MinSelection DEFAULT 0,
    MaxSelection INT NOT NULL CONSTRAINT DF_CustomizationGroups_MaxSelection DEFAULT 1,
    DisplayOrder INT NOT NULL CONSTRAINT DF_CustomizationGroups_DisplayOrder DEFAULT 1,

    CONSTRAINT FK_CustomizationGroups_MenuItems FOREIGN KEY (MenuItemId)
        REFERENCES MenuItems(MenuItemId),

    CONSTRAINT CK_CustomizationGroups_SelectionType CHECK (SelectionType IN ('Single', 'Multiple')),
    CONSTRAINT CK_CustomizationGroups_SelectionBounds CHECK (MinSelection >= 0 AND MaxSelection >= 1 AND MinSelection <= MaxSelection)
);
GO

CREATE TABLE CustomizationOptions
(
    CustomizationOptionId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CustomizationOptions PRIMARY KEY,
    CustomizationGroupId INT NOT NULL,
    OptionName NVARCHAR(200) NOT NULL,
    Description NVARCHAR(1000) NULL,
    PriceChange DECIMAL(10,2) NOT NULL CONSTRAINT DF_CustomizationOptions_PriceChange DEFAULT 0.00,
    IsDefault BIT NOT NULL CONSTRAINT DF_CustomizationOptions_IsDefault DEFAULT 0,
    IsAvailable BIT NOT NULL CONSTRAINT DF_CustomizationOptions_IsAvailable DEFAULT 1,
    DisplayOrder INT NOT NULL CONSTRAINT DF_CustomizationOptions_DisplayOrder DEFAULT 1,

    CONSTRAINT FK_CustomizationOptions_CustomizationGroups FOREIGN KEY (CustomizationGroupId)
        REFERENCES CustomizationGroups(CustomizationGroupId)
);
GO

CREATE TABLE Orders
(
    OrderId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Orders PRIMARY KEY,
    UserId INT NOT NULL,
    TotalPrice DECIMAL(10,2) NOT NULL,
    OrderStatus NVARCHAR(50) NOT NULL CONSTRAINT DF_Orders_OrderStatus DEFAULT 'Pending',
    PaymentStatus NVARCHAR(50) NOT NULL CONSTRAINT DF_Orders_PaymentStatus DEFAULT 'Unpaid',
    PaymentMethod NVARCHAR(100) NULL,
    CardLastFour NVARCHAR(4) NULL,
    CreatedAt DATETIME NOT NULL CONSTRAINT DF_Orders_CreatedAt DEFAULT GETDATE(),

    CONSTRAINT FK_Orders_Users FOREIGN KEY (UserId)
        REFERENCES Users(UserId),

    CONSTRAINT CK_Orders_TotalPrice CHECK (TotalPrice >= 0)
);
GO

CREATE TABLE OrderItems
(
    OrderItemId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_OrderItems PRIMARY KEY,
    OrderId INT NOT NULL,
    MenuItemId INT NOT NULL,
    MenuItemName NVARCHAR(150) NOT NULL,
    Quantity INT NOT NULL,
    UnitPrice DECIMAL(10,2) NOT NULL,
    CustomizationTotal DECIMAL(10,2) NOT NULL CONSTRAINT DF_OrderItems_CustomizationTotal DEFAULT 0.00,
    Subtotal DECIMAL(10,2) NOT NULL,

    CONSTRAINT FK_OrderItems_Orders FOREIGN KEY (OrderId)
        REFERENCES Orders(OrderId),

    CONSTRAINT FK_OrderItems_MenuItems FOREIGN KEY (MenuItemId)
        REFERENCES MenuItems(MenuItemId),

    CONSTRAINT CK_OrderItems_Quantity CHECK (Quantity >= 1),
    CONSTRAINT CK_OrderItems_UnitPrice CHECK (UnitPrice >= 0),
    CONSTRAINT CK_OrderItems_Subtotal CHECK (Subtotal >= 0)
);
GO

CREATE TABLE OrderItemCustomizations
(
    OrderItemCustomizationId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_OrderItemCustomizations PRIMARY KEY,
    OrderItemId INT NOT NULL,
    CustomizationOptionId INT NULL,
    OptionName NVARCHAR(200) NOT NULL,
    PriceChange DECIMAL(10,2) NOT NULL CONSTRAINT DF_OrderItemCustomizations_PriceChange DEFAULT 0.00,
    Quantity INT NOT NULL CONSTRAINT DF_OrderItemCustomizations_Quantity DEFAULT 0,

    CONSTRAINT FK_OrderItemCustomizations_OrderItems FOREIGN KEY (OrderItemId)
        REFERENCES OrderItems(OrderItemId),

    CONSTRAINT FK_OrderItemCustomizations_CustomizationOptions FOREIGN KEY (CustomizationOptionId)
        REFERENCES CustomizationOptions(CustomizationOptionId),

    CONSTRAINT CK_OrderItemCustomizations_Quantity CHECK (Quantity >= 0)
);
GO

CREATE TABLE Ratings
(
    RatingId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Ratings PRIMARY KEY,

    UserId INT NOT NULL,
    OrderId INT NOT NULL,
    OrderItemId INT NOT NULL,
    MenuItemId INT NOT NULL,
    CatererProfileId INT NOT NULL,

    MenuRating INT NOT NULL,
    CatererRating INT NOT NULL,
    Comment NVARCHAR(1000) NULL,

    CreatedAt DATETIME NOT NULL CONSTRAINT DF_Ratings_CreatedAt DEFAULT GETDATE(),

    CONSTRAINT FK_Ratings_Users FOREIGN KEY (UserId)
        REFERENCES Users(UserId),

    CONSTRAINT FK_Ratings_Orders FOREIGN KEY (OrderId)
        REFERENCES Orders(OrderId),

    CONSTRAINT FK_Ratings_OrderItems FOREIGN KEY (OrderItemId)
        REFERENCES OrderItems(OrderItemId),

    CONSTRAINT FK_Ratings_MenuItems FOREIGN KEY (MenuItemId)
        REFERENCES MenuItems(MenuItemId),

    CONSTRAINT FK_Ratings_CatererProfiles FOREIGN KEY (CatererProfileId)
        REFERENCES CatererProfiles(CatererProfileId),

    CONSTRAINT CK_Ratings_MenuRating CHECK (MenuRating BETWEEN 1 AND 5),
    CONSTRAINT CK_Ratings_CatererRating CHECK (CatererRating BETWEEN 1 AND 5),

    CONSTRAINT UQ_Ratings_User_OrderItem UNIQUE (UserId, OrderItemId)
);
GO

CREATE TABLE SystemLogs
(
    SystemLogId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SystemLogs PRIMARY KEY,
    EventType NVARCHAR(100) NOT NULL,
    Message NVARCHAR(1000) NOT NULL,
    UserId INT NULL,
    UserEmail NVARCHAR(150) NULL,
    IpAddress NVARCHAR(100) NULL,
    CreatedAt DATETIME NOT NULL CONSTRAINT DF_SystemLogs_CreatedAt DEFAULT GETDATE(),

    CONSTRAINT FK_SystemLogs_Users FOREIGN KEY (UserId)
        REFERENCES Users(UserId)
);
GO

CREATE INDEX IX_Users_RoleId ON Users(RoleId);
CREATE INDEX IX_CatererProfiles_UserId ON CatererProfiles(UserId);
CREATE INDEX IX_MenuItems_CatererProfileId ON MenuItems(CatererProfileId);
CREATE INDEX IX_CustomizationGroups_MenuItemId ON CustomizationGroups(MenuItemId);
CREATE INDEX IX_CustomizationOptions_CustomizationGroupId ON CustomizationOptions(CustomizationGroupId);
CREATE INDEX IX_Orders_UserId ON Orders(UserId);
CREATE INDEX IX_OrderItems_OrderId ON OrderItems(OrderId);
CREATE INDEX IX_OrderItemCustomizations_OrderItemId ON OrderItemCustomizations(OrderItemId);
CREATE INDEX IX_Ratings_MenuItemId ON Ratings(MenuItemId);
CREATE INDEX IX_Ratings_CatererProfileId ON Ratings(CatererProfileId);
CREATE INDEX IX_SystemLogs_CreatedAt ON SystemLogs(CreatedAt);
GO
