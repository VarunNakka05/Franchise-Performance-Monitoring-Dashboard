-- MySQL Compatible Schema for Franchise Performance Monitoring Dashboard

CREATE DATABASE IF NOT EXISTS FranchiseDB;
USE FranchiseDB;

-- 1. Users Table
CREATE TABLE IF NOT EXISTS Users (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    Username VARCHAR(100) NOT NULL UNIQUE,
    Password VARCHAR(255) NOT NULL,
    Email VARCHAR(200) NOT NULL UNIQUE,
    Contact VARCHAR(50),
    Role VARCHAR(50) NOT NULL,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
);

-- 2. Businesses Table
CREATE TABLE IF NOT EXISTS Businesses (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    Name VARCHAR(200) NOT NULL,
    Type VARCHAR(100),
    OwnerId INT NOT NULL,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (OwnerId) REFERENCES Users(Id) ON DELETE RESTRICT
);

-- 3. Franchises Table
CREATE TABLE IF NOT EXISTS Franchises (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    Name VARCHAR(200) NOT NULL,
    Location VARCHAR(200),
    BusinessId INT NOT NULL,
    OwnerId INT NOT NULL,
    IsActive BOOLEAN DEFAULT TRUE,
    QualityScore DOUBLE DEFAULT 0,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
+    LastUpdated DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    FOREIGN KEY (BusinessId) REFERENCES Businesses(Id) ON DELETE RESTRICT,
    FOREIGN KEY (OwnerId) REFERENCES Users(Id) ON DELETE RESTRICT
);

-- 4. Metrics Table
CREATE TABLE IF NOT EXISTS Metrics (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    FranchiseId INT NOT NULL,
    ProductName VARCHAR(200),
    QuantitySold INT DEFAULT 0,
    UnitPrice DECIMAL(18, 2) DEFAULT 0.00,
    Sales DECIMAL(18, 2) DEFAULT 0.00,
    Revenue DECIMAL(18, 2) DEFAULT 0.00,
    Profit DECIMAL(18, 2) DEFAULT 0.00,
    Orders INT DEFAULT 0,
    SuccessfulOrders INT DEFAULT 0,
    Stock INT DEFAULT 0,
    MinStockLevel INT DEFAULT 0,
    Quality DOUBLE DEFAULT 0.0,
    Employees INT DEFAULT 0,
    Rating DOUBLE DEFAULT 0.0,
    DateRecorded DATETIME DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (FranchiseId) REFERENCES Franchises(Id) ON DELETE CASCADE
);

-- 5. QualityScores Table
CREATE TABLE IF NOT EXISTS QualityScores (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    FranchiseId INT NOT NULL UNIQUE,
    Score DOUBLE DEFAULT 0,
    LastUpdated DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    FOREIGN KEY (FranchiseId) REFERENCES Franchises(Id) ON DELETE CASCADE
);

-- Default Admin User (Password: admin123)
-- Note: In the app, passwords should be hashed. The seeder handles this automatically if table is empty.
INSERT IGNORE INTO Users (Username, Password, Email, Role) 
VALUES ('admin', 'PMW7S6S8S8v/0=...', 'admin@example.com', 'Admin');
