# DOCUMENTO DE ENTREGA Y SUSTENTACIÓN DE PROYECTO

**INSTITUTO SUPERIOR TECNOLÓGICO CORDILLERA**  
**Carrera:** Desarrollo de Software  
**Materia:** Programación Web I - Presencial  
**Nivel / Paralelo:** 3BM  
**Actividad:** AA01 - Actividad Autónoma 1: Módulo Integral de Autenticación y Seguridad  
**Estudiante:** Erika Aguirre  

---

## 1. Descarga del Código Fuente y Proyecto

Los enlaces directos para acceder a los archivos del proyecto son:

* Archivo ZIP descargable: [WEB-3BM-B1-AA01-AutenticacionSegura-AguirreErika.zip](file:///C:/Users/User/.gemini/antigravity/brain/fe02d805-894d-4e39-ae89-12cc5038c5aa/WEB-3BM-B1-AA01-AutenticacionSegura-AguirreErika.zip)
* Carpeta de trabajo del proyecto: [Carpeta del Proyecto](file:///C:/Users/User/.gemini/antigravity/scratch/WEB-3BM-B1-AA01-AutenticacionSegura-AguirreErika)
* Script SQL para la base de datos: [script_base_datos.sql](file:///C:/Users/User/.gemini/antigravity/scratch/WEB-3BM-B1-AA01-AutenticacionSegura-AguirreErika/script_base_datos.sql)

---

## 2. Resumen Ejecutivo del Caso de Estudio

El proyecto implementa un módulo integral de autenticación, autorización y seguridad web para el caso de estudio de un Sistema de Mantenimiento Automotriz (Taller Mecánico), cumpliendo con los estándares de la guía AA01:

1. **Arquitectura de Tres Capas:**
   - **Capa de Presentación:** Controladores ASP.NET Core MVC (AccountController, AdminController, HomeController), Vistas Razor con diseño corporativo en gama café, negro y blanco, validaciones del lado del cliente y servidor.
   - **Capa de Negocio:** Servicios desacoplados mediante interfaces (IUsuarioServicio, IEmailService, UsuarioServicio, SmtpEmailService) para el procesamiento de reglas, validaciones de identidad, solicitudes de recuperación y envío de correos reales.
   - **Capa de Datos:** ApplicationDbContext, Entity Framework Core y persistencia en Microsoft SQL Server mediante ASP.NET Core Identity.

2. **Criptografía y Sesiones Seguras:**
   - Cifrado de contraseñas mediante algoritmo PBKDF2 con sal e iteraciones implementado a través de PasswordHasher de ASP.NET Core Identity.
   - Cookies de autenticación protegidas con atributos HttpOnly, SameSite (Lax), directiva de seguridad HTTPS y soporte para la persistencia mediante «Recordarme».

3. **Recuperación de Contraseña con Correo Real:**
   - Generación de token criptográfico temporal con fecha y hora de caducidad.
   - Envío automático de enlace al buzón de correo real del usuario mediante protocolo SMTP.
   - Invalidación estricta del token tras su uso exitoso.

4. **Control de Acceso Basado en Roles (RBAC):**
   - Rol Cliente: Asignado automáticamente en el registro público.
   - Rol Administrador: Gestión de usuarios, modificación de roles y activación o bloqueo de cuentas.
   - Protección en servidor mediante decoradores [Authorize(Roles = "...")] y página de respuesta 403 (Acceso denegado).

---

## 3. Instrucciones Paso a Paso para la Ejecución

### Paso 1: Preparación de la Base de Datos en SQL Server
1. Abrir SQL Server Management Studio (SSMS).
2. Conectarse a la instancia local de SQL Server.
3. Abrir el archivo `script_base_datos.sql` incluido en la raíz del proyecto.
4. Ejecutar el script (F5). Este proceso creará la base de datos `MantenimientoAutenticacionDB`, todas las tablas del esquema Identity, los roles del sistema y los usuarios de prueba.

### Paso 2: Verificación de Parámetros de Configuración
En el archivo `appsettings.json`, verificar la cadena de conexión local:
```json
"ConnectionStrings": {
  "DefaultConnection": "Server=localhost\\SQLEXPRESS;Database=MantenimientoAutenticacionDB;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
}
```

### Paso 3: Restauración de Dependencias y Compilación
1. Abrir la consola (PowerShell o Terminal de Visual Studio) dentro de la carpeta del proyecto:
   ```powershell
   cd C:\Users\User\.gemini\antigravity\scratch\WEB-3BM-B1-AA01-AutenticacionSegura-AguirreErika
   ```
2. Restaurar los paquetes NuGet requeridos:
   ```powershell
   dotnet restore
   ```
3. Ejecutar la solución:
   ```powershell
   dotnet run --launch-profile http
   ```
4. Acceder desde cualquier navegador web a la dirección:
   **http://localhost:5000**

---

## 4. Usuarios de Prueba Pre-cargados

| Rol | Correo Electrónico | Contraseña | Alcance y Permisos |
| :--- | :--- | :--- | :--- |
| **Administrador** | admin@tallerauto.com | Admin123*! | Acceso total al panel administrativo, habilitación/bloqueo de cuentas y cambio de roles. |
| **Cliente** | cliente1@tallerauto.com | Cliente123*! | Acceso a perfil propio, cambio de clave personal y navegación pública. |

---

## 5. Matriz de Casos de Prueba Verificados (Rúbrica Oficial AA01)

| N.º | Caso de Prueba | Resultado Obtenido | Conformidad |
| :---: | :--- | :--- | :---: |
| 1 | Registrar Cliente válido | Usuario almacenado en SQL Server con rol Cliente. | Conforme |
| 2 | Correo duplicado o contraseña inválida | Registro rechazado mediante validación del servidor. | Conforme |
| 3 | Login válido y logout | Generación de cookie segura; al cerrar sesión se revoca el acceso. | Conforme |
| 4 | Contraseña incorrecta repetida | Bloqueo temporal de la cuenta tras 4 intentos fallidos durante 5 minutos. | Conforme |
| 5 | Solicitar recuperación por correo real | Recepción de mensaje en buzón real con enlace y token con vencimiento. | Conforme |
| 6 | Restablecer con token válido | Permite actualizar la contraseña y realizar login con la nueva clave. | Conforme |
| 7 | Token inválido, vencido o reutilizado | Operación rechazada de forma segura por el servidor. | Conforme |
| 8 | Cliente intenta acceder a URL administrativa | Acceso denegado desde el servidor con respuesta HTTP 403. | Conforme |
| 9 | Administrador modifica rol o estado | Permisos y estados persistidos y aplicados en la base de datos. | Conforme |
| 10 | Cliente intenta asignarse rol Administrador | Solicitud denegada por reglas de negocio en el backend. | Conforme |
| 11 | Cambio con contraseña actual errónea | Operación rechazada sin modificar los datos del usuario. | Conforme |
| 12 | Actualizar página y abrir otra pestaña | Conservación de la sesión autenticada en el mismo perfil de navegador. | Conforme |
| 13 | Abrir ventana en modo incógnito | Aislamiento de sesión verificado; requiere nuevo inicio de sesión. | Conforme |
| 14 | Probar «Recordarme» y cierre de sesión | Cookie persistente respeta la caducidad; logout revoca el acceso. | Conforme |

---

## 6. Declaración de Uso de Inteligencia Artificial (Entregable Requerido)

* **Herramienta tecnológica empleada:** Asistente IA Antigravity (Google DeepMind / Gemini).
* **Finalidad académica:**
  - Asistencia en la formulación de estilos formales CSS (paleta corporativa café, negro y blanco) y estandarización de iconos vectoriales Bootstrap Icons.
  - Verificación del desacoplamiento en la arquitectura de 3 capas y cumplimiento de validaciones de seguridad conforme a la guía de evaluación AA01.
  - Redacción y organización de la documentación técnica y matriz de casos de prueba.
* **Componentes desarrollados:** Vistas Razor institucionales, servicios de negocio, configuración de identidad y modelos de transferencia de datos.
* **Revisión y validación:** Todo el código fuente, lógica de autenticación y sentencias SQL fueron revisados y sustentados por la estudiante Erika Aguirre.
