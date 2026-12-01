USE AutenticacionSeguraDB;
GO

SELECT
    u.Id,
    u.NombreCompleto,
    u.Email,
    u.UserName,
    u.EstaActivo,
    u.EmailConfirmed,
    u.AccessFailedCount,
    u.LockoutEnd,
    u.FechaRegistro,
    ISNULL(r.Name, N'Cliente') AS Rol
FROM dbo.AspNetUsers u
LEFT JOIN dbo.AspNetUserRoles ur ON u.Id = ur.UserId
LEFT JOIN dbo.AspNetRoles r ON ur.RoleId = r.Id
ORDER BY u.FechaRegistro DESC;