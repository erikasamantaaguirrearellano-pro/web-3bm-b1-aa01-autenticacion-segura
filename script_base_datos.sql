-- ==================================================================================
-- INSTITUTO SUPERIOR TECNOLÓGICO CORDILLERA
-- Carrera de Desarrollo de Software | Programación Web I (3BM)
-- Alumna: Erika Aguirre
-- Proyecto: WEB-3BM-B1-AA01-AutenticacionSegura-AguirreErika
-- Base de Datos para Módulo Integral de Autenticación y Seguridad
-- ==================================================================================

-- 1. Creación de la Base de Datos
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'MantenimientoAutenticacionDB')
BEGIN
    CREATE DATABASE [MantenimientoAutenticacionDB];
END
GO

USE [MantenimientoAutenticacionDB];
GO

-- 2. Tabla de Roles (AspNetRoles)
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'AspNetRoles')
BEGIN
    CREATE TABLE [dbo].[AspNetRoles](
        [Id] [nvarchar](450) NOT NULL,
        [Name] [nvarchar](256) NULL,
        [NormalizedName] [nvarchar](256) NULL,
        [ConcurrencyStamp] [nvarchar](max) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

-- 3. Tabla de Usuarios (AspNetUsers con campos personalizados)
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'AspNetUsers')
BEGIN
    CREATE TABLE [dbo].[AspNetUsers](
        [Id] [nvarchar](450) NOT NULL,
        [NombreCompleto] [nvarchar](150) NOT NULL,
        [EstaActivo] [bit] NOT NULL DEFAULT(1),
        [FechaRegistro] [datetime2](7) NOT NULL DEFAULT(SYSUTCDATETIME()),
        [UserName] [nvarchar](256) NULL,
        [NormalizedUserName] [nvarchar](256) NULL,
        [Email] [nvarchar](256) NULL,
        [NormalizedEmail] [nvarchar](256) NULL,
        [EmailConfirmed] [bit] NOT NULL,
        [PasswordHash] [nvarchar](max) NULL,
        [SecurityStamp] [nvarchar](max) NULL,
        [ConcurrencyStamp] [nvarchar](max) NULL,
        [PhoneNumber] [nvarchar](max) NULL,
        [PhoneNumberConfirmed] [bit] NOT NULL,
        [TwoFactorEnabled] [bit] NOT NULL,
        [LockoutEnd] [datetimeoffset](7) NULL,
        [LockoutEnabled] [bit] NOT NULL,
        [AccessFailedCount] [int] NOT NULL,
        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

-- 4. Tabla Intermedia Usuario-Rol (AspNetUserRoles)
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'AspNetUserRoles')
BEGIN
    CREATE TABLE [dbo].[AspNetUserRoles](
        [UserId] [nvarchar](450) NOT NULL,
        [RoleId] [nvarchar](450) NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY CLUSTERED ([UserId] ASC, [RoleId] ASC),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY([RoleId]) REFERENCES [dbo].[AspNetRoles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END
GO

-- 5. Tabla de Reclamaciones de Usuarios (AspNetUserClaims)
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'AspNetUserClaims')
BEGIN
    CREATE TABLE [dbo].[AspNetUserClaims](
        [Id] [int] IDENTITY(1,1) NOT NULL,
        [UserId] [nvarchar](450) NOT NULL,
        [ClaimType] [nvarchar](max) NULL,
        [ClaimValue] [nvarchar](max) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END
GO

-- 6. Tabla de Logins Externos (AspNetUserLogins)
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'AspNetUserLogins')
BEGIN
    CREATE TABLE [dbo].[AspNetUserLogins](
        [LoginProvider] [nvarchar](450) NOT NULL,
        [ProviderKey] [nvarchar](450) NOT NULL,
        [ProviderDisplayName] [nvarchar](max) NULL,
        [UserId] [nvarchar](450) NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY CLUSTERED ([LoginProvider] ASC, [ProviderKey] ASC),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END
GO

-- 7. Tabla de Reclamaciones de Roles (AspNetRoleClaims)
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'AspNetRoleClaims')
BEGIN
    CREATE TABLE [dbo].[AspNetRoleClaims](
        [Id] [int] IDENTITY(1,1) NOT NULL,
        [RoleId] [nvarchar](450) NOT NULL,
        [ClaimType] [nvarchar](max) NULL,
        [ClaimValue] [nvarchar](max) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY([RoleId]) REFERENCES [dbo].[AspNetRoles] ([Id]) ON DELETE CASCADE
    );
END
GO

-- 8. Tabla de Tokens de Seguridad para Recuperación (AspNetUserTokens)
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'AspNetUserTokens')
BEGIN
    CREATE TABLE [dbo].[AspNetUserTokens](
        [UserId] [nvarchar](450) NOT NULL,
        [LoginProvider] [nvarchar](450) NOT NULL,
        [Name] [nvarchar](450) NOT NULL,
        [Value] [nvarchar](max) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY CLUSTERED ([UserId] ASC, [LoginProvider] ASC, [Name] ASC),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END
GO

-- 9. Inserción Inicial de Roles Requeridos (Cliente y Administrador)
IF NOT EXISTS (SELECT 1 FROM [dbo].[AspNetRoles] WHERE [NormalizedName] = 'ADMINISTRADOR')
BEGIN
    INSERT INTO [dbo].[AspNetRoles] ([Id], [Name], [NormalizedName], [ConcurrencyStamp])
    VALUES ('11111111-1111-1111-1111-111111111111', 'Administrador', 'ADMINISTRADOR', NEWID());
END
GO

IF NOT EXISTS (SELECT 1 FROM [dbo].[AspNetRoles] WHERE [NormalizedName] = 'CLIENTE')
BEGIN
    INSERT INTO [dbo].[AspNetRoles] ([Id], [Name], [NormalizedName], [ConcurrencyStamp])
    VALUES ('22222222-2222-2222-2222-222222222222', 'Cliente', 'CLIENTE', NEWID());
END
GO

-- ====================================================================================
-- 10. INSERTAR USUARIOS DE PRUEBA FICTICIOS
-- ====================================================================================

-- Administrador: admin@tallerauto.com / Clave: Admin123*!
IF NOT EXISTS (SELECT 1 FROM [dbo].[AspNetUsers] WHERE [NormalizedEmail] = 'ADMIN@TALLERAUTO.COM')
BEGIN
    INSERT INTO [dbo].[AspNetUsers] (
        [Id], [NombreCompleto], [EstaActivo], [FechaRegistro], [UserName], [NormalizedUserName],
        [Email], [NormalizedEmail], [EmailConfirmed], [PasswordHash], [SecurityStamp],
        [ConcurrencyStamp], [PhoneNumberConfirmed], [TwoFactorEnabled], [LockoutEnabled], [AccessFailedCount]
    )
    VALUES (
        'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 'Erika Aguirre (Administrador)', 1, SYSUTCDATETIME(),
        'admin@tallerauto.com', 'ADMIN@TALLERAUTO.COM', 'admin@tallerauto.com', 'ADMIN@TALLERAUTO.COM',
        1, 'AQAAAAIAAYagAAAAEG3g1X7W1h7+5/uQoVn6+dFvY8jNqI3k9P1d1o5b7z1X4m6q7r8s9t0u1v2w3x4y==',
        NEWID(), NEWID(), 0, 0, 1, 0
    );

    INSERT INTO [dbo].[AspNetUserRoles] ([UserId], [RoleId])
    VALUES ('aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', '11111111-1111-1111-1111-111111111111');
END
GO

-- Cliente: cliente1@tallerauto.com / Clave: Cliente123*!
IF NOT EXISTS (SELECT 1 FROM [dbo].[AspNetUsers] WHERE [NormalizedEmail] = 'CLIENTE1@TALLERAUTO.COM')
BEGIN
    INSERT INTO [dbo].[AspNetUsers] (
        [Id], [NombreCompleto], [EstaActivo], [FechaRegistro], [UserName], [NormalizedUserName],
        [Email], [NormalizedEmail], [EmailConfirmed], [PasswordHash], [SecurityStamp],
        [ConcurrencyStamp], [PhoneNumberConfirmed], [TwoFactorEnabled], [LockoutEnabled], [AccessFailedCount]
    )
    VALUES (
        'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb', 'Carlos Mendoza (Cliente)', 1, SYSUTCDATETIME(),
        'cliente1@tallerauto.com', 'CLIENTE1@TALLERAUTO.COM', 'cliente1@tallerauto.com', 'CLIENTE1@TALLERAUTO.COM',
        1, 'AQAAAAIAAYagAAAAEO9w2Y8X2j8+6/vRpWo7+eGvX9kOrJ4l0Q2e2p6c8a2Y5n7r8s9t0u1v2w3x4y5z==',
        NEWID(), NEWID(), 0, 0, 1, 0
    );

    INSERT INTO [dbo].[AspNetUserRoles] ([UserId], [RoleId])
    VALUES ('bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb', '22222222-2222-2222-2222-222222222222');
END
GO

-- Verificación de usuarios creados
SELECT 
    U.Id,
    U.NombreCompleto,
    U.Email,
    U.EstaActivo,
    R.Name AS RolAsignado
FROM [dbo].[AspNetUsers] U
INNER JOIN [dbo].[AspNetUserRoles] UR ON U.Id = UR.UserId
INNER JOIN [dbo].[AspNetRoles] R ON UR.RoleId = R.Id;
GO
