GO
USE Pixel;
GO

CREATE TABLE dbo.Categories (
    CategoryID INT IDENTITY(1,1) PRIMARY KEY,
    CategoryName NVARCHAR(100) NOT NULL UNIQUE
);
GO

CREATE TABLE dbo.Manufacturers (
    ManufacturerID INT IDENTITY(1,1) PRIMARY KEY,
    ManufacturerName NVARCHAR(150) NOT NULL UNIQUE
);
GO

CREATE TABLE dbo.Suppliers (
    SupplierID INT IDENTITY(1,1) PRIMARY KEY,
    SupplierName NVARCHAR(200) NOT NULL UNIQUE
);
GO

CREATE TABLE dbo.Units (
    UnitID INT IDENTITY(1,1) PRIMARY KEY,
    UnitName NVARCHAR(30) NOT NULL UNIQUE
);
GO

CREATE TABLE dbo.Products (
    ProductID INT IDENTITY(1,1) PRIMARY KEY,
    Article NVARCHAR(20) NOT NULL UNIQUE,
    ProductName NVARCHAR(200) NOT NULL,
    CategoryID INT NOT NULL,
    Description NVARCHAR(1000) NULL,
    ManufacturerID INT NOT NULL,
    SupplierID INT NOT NULL,
    Price DECIMAL(12,2) NOT NULL CHECK (Price >= 0),
    UnitID INT NOT NULL,
    StockQuantity INT NOT NULL CHECK (StockQuantity >= 0),
    DiscountPercent DECIMAL(5,2) NOT NULL DEFAULT (0) CHECK (DiscountPercent >= 0 AND DiscountPercent <= 100),
    PhotoPath NVARCHAR(300) NULL,
    CONSTRAINT FK_Products_Categories FOREIGN KEY (CategoryID) REFERENCES dbo.Categories(CategoryID),
    CONSTRAINT FK_Products_Manufacturers FOREIGN KEY (ManufacturerID) REFERENCES dbo.Manufacturers(ManufacturerID),
    CONSTRAINT FK_Products_Suppliers FOREIGN KEY (SupplierID) REFERENCES dbo.Suppliers(SupplierID),
    CONSTRAINT FK_Products_Units FOREIGN KEY (UnitID) REFERENCES dbo.Units(UnitID)
);
GO

CREATE TABLE dbo.Roles (
    RoleID INT IDENTITY(1,1) PRIMARY KEY,
    RoleName NVARCHAR(30) NOT NULL UNIQUE
);
GO

CREATE TABLE dbo.Users (
    UserID INT IDENTITY(1,1) PRIMARY KEY,
    FullName NVARCHAR(200) NOT NULL,
    RoleID INT NOT NULL,
    Login NVARCHAR(50) NOT NULL UNIQUE,
    Password NVARCHAR(100) NOT NULL,
    CONSTRAINT FK_Users_Roles FOREIGN KEY (RoleID) REFERENCES dbo.Roles(RoleID)
);
GO

CREATE TABLE dbo.PickupPoints (
    PickupPointID INT IDENTITY(1,1) PRIMARY KEY,
    PickupPointAddress NVARCHAR(250) NOT NULL UNIQUE
);
GO

CREATE TABLE dbo.OrderStatuses (
    OrderStatusID INT IDENTITY(1,1) PRIMARY KEY,
    StatusName NVARCHAR(40) NOT NULL UNIQUE
);
GO

CREATE TABLE dbo.Orders (
    OrderID INT IDENTITY(1,1) PRIMARY KEY,
    OrderArticle NVARCHAR(20) NOT NULL UNIQUE,
    OrderStatusID INT NOT NULL,
    PickupPointID INT NOT NULL,
    OrderDate DATE NOT NULL,
    IssueDate DATE NULL,
    CONSTRAINT FK_Orders_OrderStatuses FOREIGN KEY (OrderStatusID) REFERENCES dbo.OrderStatuses(OrderStatusID),
    CONSTRAINT FK_Orders_PickupPoints FOREIGN KEY (PickupPointID) REFERENCES dbo.PickupPoints(PickupPointID),
    CONSTRAINT CK_Orders_Dates CHECK (IssueDate IS NULL OR IssueDate >= OrderDate)
);
GO

CREATE TABLE dbo.OrderItems (
    OrderID INT NOT NULL,
    ProductID INT NOT NULL,
    Quantity INT NOT NULL CHECK (Quantity > 0),
    CONSTRAINT PK_OrderItems PRIMARY KEY (OrderID, ProductID),
    CONSTRAINT FK_OrderItems_Orders FOREIGN KEY (OrderID) REFERENCES dbo.Orders(OrderID),
    CONSTRAINT FK_OrderItems_Products FOREIGN KEY (ProductID) REFERENCES dbo.Products(ProductID)
);
GO

