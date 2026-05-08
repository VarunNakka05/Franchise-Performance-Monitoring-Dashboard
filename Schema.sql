CREATE DATABASE FranchiseDB;
GO

USE FranchiseDB;
GO

CREATE TABLE Users (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Username NVARCHAR(100) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(MAX) NOT NULL,
    Email NVARCHAR(200) NOT NULL UNIQUE,
    Contact NVARCHAR(50),
    Role NVARCHAR(50) NOT NULL,
    CreatedAt DATETIME DEFAULT GETDATE()
);
GO

CREATE TABLE Businesses (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(200) NOT NULL,
    Type NVARCHAR(100),
    OwnerId INT NOT NULL,
    CreatedAt DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (OwnerId) REFERENCES Users(Id)
);
GO

CREATE TABLE Franchises (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(200) NOT NULL,
    Location NVARCHAR(200),
    BusinessId INT NOT NULL,
    OwnerId INT NOT NULL,
    IsActive BIT DEFAULT 1,
    CreatedAt DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (BusinessId) REFERENCES Businesses(Id),
    FOREIGN KEY (OwnerId) REFERENCES Users(Id)
);
GO

CREATE TABLE Metrics (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    FranchiseId INT NOT NULL,
    Sales DECIMAL(18, 2),
    Revenue DECIMAL(18, 2),
    Profit DECIMAL(18, 2),
    Orders INT,
    Stock INT,
    Quality FLOAT,
    Employees INT,
    Rating FLOAT,
    DateRecorded DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (FranchiseId) REFERENCES Franchises(Id)
);
GO

-- Sample Data

-- Users
-- Note: Passwords should be hashed. These are placeholders.
INSERT INTO Users (Username, PasswordHash, Email, Role) VALUES 
('admin', 'admin123', 'admin@franchise.com', 'Admin'),
('biz_owner', 'owner123', 'owner@mcdonalds.com', 'Business Owner'),
('fran_owner', 'franchise123', 'fran1@mcdonalds.com', 'Franchise Owner');

-- Business
INSERT INTO Businesses (Name, Type, OwnerId) VALUES 
('McDonalds', 'Fast Food', 2);

-- Franchise
INSERT INTO Franchises (Name, Location, BusinessId, OwnerId) VALUES 
('McDonalds NYC', 'New York, NY', 1, 3);

-- Metrics
INSERT INTO Metrics (FranchiseId, Sales, Revenue, Profit, Orders, Stock, Quality, Employees, Rating) VALUES 
(1, 50000, 45000, 10000, 1500, 200, 95.5, 12, 4.8);
