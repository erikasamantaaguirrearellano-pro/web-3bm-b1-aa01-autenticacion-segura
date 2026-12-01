-- ============================================================
-- 1. CREAR BASE DE DATOS
-- ============================================================
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'AutenticacionSeguraDB')
BEGIN
    CREATE DATABASE AutenticacionSeguraDB;
END
GO

USE AutenticacionSeguraDB;
GO

-- ============================================================
-- 2. TABLA DE ROLES (AspNetRoles)
-- ============================================================
IF OBJECT_ID(N'dbo.AspNetRoles', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AspNetRoles (
        Id NVARCHAR(450) NOT NULL PRIMARY KEY,
        Name NVARCHAR(256) NULL,
        NormalizedName NVARCHAR(256) NULL,
        ConcurrencyStamp NVARCHAR(MAX) NULL
    );

    CREATE UNIQUE INDEX RoleNameIndex
        ON dbo.AspNetRoles (NormalizedName)
        WHERE NormalizedName IS NOT NULL;
END
GO

-- ============================================================
-- 3. TABLA DE USUARIOS (AspNetUsers + columnas ApplicationUser)
-- ============================================================
IF OBJECT_ID(N'dbo.AspNetUsers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AspNetUsers (
        Id NVARCHAR(450) NOT NULL PRIMARY KEY,
        NombreCompleto NVARCHAR(MAX) NOT NULL DEFAULT '',
        EstaActivo BIT NOT NULL DEFAULT 1,
        FechaRegistro DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
        UserName NVARCHAR(256) NULL,
        NormalizedUserName NVARCHAR(256) NULL,
        Email NVARCHAR(256) NULL,
        NormalizedEmail NVARCHAR(256) NULL,
        EmailConfirmed BIT NOT NULL DEFAULT 0,
        PasswordHash NVARCHAR(MAX) NULL,
        SecurityStamp NVARCHAR(MAX) NULL,
        ConcurrencyStamp NVARCHAR(MAX) NULL,
        PhoneNumber NVARCHAR(MAX) NULL,
        PhoneNumberConfirmed BIT NOT NULL DEFAULT 0,
        TwoFactorEnabled BIT NOT NULL DEFAULT 0,
        LockoutEnd DATETIMEOFFSET NULL,
        LockoutEnabled BIT NOT NULL DEFAULT 0,
        AccessFailedCount INT NOT NULL DEFAULT 0
    );

    CREATE INDEX EmailIndex
        ON dbo.AspNetUsers (NormalizedEmail);

    CREATE UNIQUE INDEX UserNameIndex
        ON dbo.AspNetUsers (NormalizedUserName)
        WHERE NormalizedUserName IS NOT NULL;
END
GO

-- ============================================================
-- 4. TABLAS AUXILIARES DE IDENTITY
-- ============================================================
IF OBJECT_ID(N'dbo.AspNetUserRoles', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AspNetUserRoles (
        UserId NVARCHAR(450) NOT NULL,
        RoleId NVARCHAR(450) NOT NULL,
        PRIMARY KEY (UserId, RoleId),
        CONSTRAINT FK_AspNetUserRoles_AspNetRoles_RoleId
            FOREIGN KEY (RoleId) REFERENCES dbo.AspNetRoles (Id) ON DELETE CASCADE,
        CONSTRAINT FK_AspNetUserRoles_AspNetUsers_UserId
            FOREIGN KEY (UserId) REFERENCES dbo.AspNetUsers (Id) ON DELETE CASCADE
    );

    CREATE INDEX IX_AspNetUserRoles_RoleId
        ON dbo.AspNetUserRoles (RoleId);
END
GO

IF OBJECT_ID(N'dbo.AspNetUserClaims', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AspNetUserClaims (
        Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        UserId NVARCHAR(450) NOT NULL,
        ClaimType NVARCHAR(MAX) NULL,
        ClaimValue NVARCHAR(MAX) NULL,
        CONSTRAINT FK_AspNetUserClaims_AspNetUsers_UserId
            FOREIGN KEY (UserId) REFERENCES dbo.AspNetUsers (Id) ON DELETE CASCADE
    );

    CREATE INDEX IX_AspNetUserClaims_UserId
        ON dbo.AspNetUserClaims (UserId);
END
GO

IF OBJECT_ID(N'dbo.AspNetUserLogins', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AspNetUserLogins (
        LoginProvider NVARCHAR(450) NOT NULL,
        ProviderKey NVARCHAR(450) NOT NULL,
        ProviderDisplayName NVARCHAR(MAX) NULL,
        UserId NVARCHAR(450) NOT NULL,
        PRIMARY KEY (LoginProvider, ProviderKey),
        CONSTRAINT FK_AspNetUserLogins_AspNetUsers_UserId
            FOREIGN KEY (UserId) REFERENCES dbo.AspNetUsers (Id) ON DELETE CASCADE
    );

    CREATE INDEX IX_AspNetUserLogins_UserId
        ON dbo.AspNetUserLogins (UserId);
END
GO

IF OBJECT_ID(N'dbo.AspNetUserTokens', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AspNetUserTokens (
        UserId NVARCHAR(450) NOT NULL,
        LoginProvider NVARCHAR(450) NOT NULL,
        Name NVARCHAR(450) NOT NULL,
        Value NVARCHAR(MAX) NULL,
        PRIMARY KEY (UserId, LoginProvider, Name),
        CONSTRAINT FK_AspNetUserTokens_AspNetUsers_UserId
            FOREIGN KEY (UserId) REFERENCES dbo.AspNetUsers (Id) ON DELETE CASCADE
    );
END
GO

IF OBJECT_ID(N'dbo.AspNetRoleClaims', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AspNetRoleClaims (
        Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        RoleId NVARCHAR(450) NOT NULL,
        ClaimType NVARCHAR(MAX) NULL,
        ClaimValue NVARCHAR(MAX) NULL,
        CONSTRAINT FK_AspNetRoleClaims_AspNetRoles_RoleId
            FOREIGN KEY (RoleId) REFERENCES dbo.AspNetRoles (Id) ON DELETE CASCADE
    );

    CREATE INDEX IX_AspNetRoleClaims_RoleId
        ON dbo.AspNetRoleClaims (RoleId);
END
GO

-- ============================================================
-- 5. ROLES BASE: Admin Y Cliente
-- ============================================================
IF NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles WHERE NormalizedName = N'ADMIN')
BEGIN
    INSERT INTO dbo.AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp)
    VALUES (NEWID(), N'Admin', N'ADMIN', NEWID());
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles WHERE NormalizedName = N'CLIENTE')
BEGIN
    INSERT INTO dbo.AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp)
    VALUES (NEWID(), N'Cliente', N'CLIENTE', NEWID());
END
GO

-- ============================================================
-- 6. ASIGNAR ROLES SI LOS USUARIOS YA EXISTEN EN AspNetUsers
-- ============================================================
DECLARE @AdminUserId NVARCHAR(450) = (
    SELECT TOP 1 Id FROM dbo.AspNetUsers WHERE UPPER(Email) = N'ADMIN@GMAIL.COM'
);
DECLARE @AdminRoleId NVARCHAR(450) = (
    SELECT TOP 1 Id FROM dbo.AspNetRoles WHERE NormalizedName = N'ADMIN'
);

IF @AdminUserId IS NOT NULL AND @AdminRoleId IS NOT NULL
BEGIN
    DELETE FROM dbo.AspNetUserRoles WHERE UserId = @AdminUserId;
    INSERT INTO dbo.AspNetUserRoles (UserId, RoleId) VALUES (@AdminUserId, @AdminRoleId);
END

DECLARE @ClienteUserId NVARCHAR(450) = (
    SELECT TOP 1 Id FROM dbo.AspNetUsers WHERE UPPER(Email) = N'ERIKASAMANTAAGUIRREARELLANO@GMAIL.COM'
);
DECLARE @ClienteRoleId NVARCHAR(450) = (
    SELECT TOP 1 Id FROM dbo.AspNetRoles WHERE NormalizedName = N'CLIENTE'
);

IF @ClienteUserId IS NOT NULL AND @ClienteRoleId IS NOT NULL
BEGIN
    DELETE FROM dbo.AspNetUserRoles WHERE UserId = @ClienteUserId;
    INSERT INTO dbo.AspNetUserRoles (UserId, RoleId) VALUES (@ClienteUserId, @ClienteRoleId);
END
GO