# WEB-3BM-B1-AA01-AutenticacionSegura-AguirreErika

**Carrera:** Desarrollo de Software  
**Materia:** Programación Web I (3BM)  
**Estudiante:** Erika Aguirre  
**Actividad:** AA01 - Módulo Integral de Autenticación y Seguridad  

---

## 📌 Descripción del Proyecto
Módulo de autenticación y autorización web para el caso de estudio de un Sistema de Taller Automotriz, desarrollado bajo arquitectura de tres capas (Presentación, Negocio y Datos) con persistencia en **SQL Server** mediante **ASP.NET Core Identity** y **Entity Framework Core**.

---

## 🚀 Requisitos e Instalación

### 1. Preparar la Base de Datos
1. Abrir **SQL Server Management Studio (SSMS)**.
2. Abrir y ejecutar el script `script_base_datos.sql` incluido en la raíz de este repositorio.
   - Crea la base de datos `MantenimientoAutenticacionDB`.
   - Crea las tablas de Identity con los campos personalizados (`NombreCompleto`, `EstaActivo`, `FechaRegistro`).
   - Carga los roles `Administrador` y `Cliente`.
   - Carga los usuarios de prueba ficticios.

### 2. Configurar Cadena de Conexión y SMTP
En `appsettings.json`, verificar:
- La cadena de conexión a tu servidor SQL Server local.
- Las credenciales de correo SMTP para la recuperación con correo real.

### 3. Ejecutar el Proyecto
En la terminal dentro de esta carpeta:
```bash
dotnet run
```
O abrir la carpeta en **Visual Studio** / **VS Code** y presionar **F5**.

---

## 👥 Cuentas de Prueba Pre-cargadas

| Rol | Correo Electrónico | Contraseña |
| :--- | :--- | :--- |
| **Administrador** | `admin@tallerauto.com` | `Admin123*!` |
| **Cliente** | `cliente1@tallerauto.com` | `Cliente123*!` |

---

## 🧪 Casos de Prueba Verificados
1. **Registro:** Formulario con nombre, correo y contraseña. Rol asignado por defecto: `Cliente`.
2. **Login y Logout:** Cookie de sesión segura (`HttpOnly`, `SameSite=Lax`, `SecurePolicy=Always`).
3. **Bloqueo de cuenta:** Bloqueo temporal tras 4 intentos fallidos durante 5 minutos.
4. **Recuperación con correo real:** Envío de token temporal mediante `IEmailService` (SMTP).
5. **Control de Acceso:** Protección con `[Authorize(Roles = "Administrador")]`. Si un cliente intenta acceder a `/Admin/Usuarios`, se muestra pantalla de **Acceso Denegado (403)**.
6. **Administración de Usuarios:** El Administrador puede habilitar/deshabilitar cuentas y cambiar roles, con protección para no desactivar al último administrador activo.
