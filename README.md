# SistemaEventos

Aplicación web ASP.NET Core MVC para la gestión y venta de boletos de eventos. El sistema permite a los administradores administrar eventos y usuarios, y a los clientes consultar el catálogo, seleccionar asientos, confirmar compras y consultar sus boletos.

### Datos académicos

| Dato | Detalle |
|------|---------|
| Universidad | Universidad Fidélitas |
| Curso | Programación Avanzada (SC-701) |
| Profesor | Richard Arce Vargas |
| Periodo | III cuatrimestre de 2026 |

---

## Integrantes del equipo

| # | Nombre completo |
|---|-----------------|
| 1 | Gustavo Montoya Bolaños |
| 2 | Valeria Brenes Quesada |
| 3 | Andreina Bolaños Valverde |
| 4 | Genesis Gonzalez Elizondo |

---

## Repositorio

[https://github.com/eelizondogene-rgb/ProyectoFinal_ProgramacionAvanzada](https://github.com/eelizondogene-rgb/ProyectoFinal_ProgramacionAvanzada)

---

## Tecnologías y requisitos

### Tecnologías

| Tecnología | Uso en el proyecto |
|------------|--------------------|
| ASP.NET Core MVC | Presentación web (controladores y vistas Razor) |
| .NET 10 (`net10.0`) | Framework de destino de todos los proyectos |
| Entity Framework Core 10 + SQL Server | Persistencia y migraciones |
| Autenticación por cookies | Inicio de sesión con roles `Administrador` y `Cliente` |
| AutoMapper | Mapeo entre entidades y DTOs |
| ASP.NET Core Identity (`PasswordHasher`) | Hash de contraseñas (sin Identity UI completo) |
| xUnit | Pruebas unitarias e integración |
| Bootstrap, jQuery, DataTables, SweetAlert2 | Interfaz de administración y cliente |

### Requisitos de instalación

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server (Express, Developer o LocalDB) con autenticación de Windows o SQL
- Visual Studio 2022/2026 (o superior) con carga de trabajo de desarrollo web ASP.NET, **o** Visual Studio Code + extensión C#
- Herramientas de línea de comandos de EF Core (opcionales si se usan migraciones):

```bash
dotnet tool install --global dotnet-ef
```

---

## Arquitectura por capas

La solución sigue una separación en capas con dependencias hacia el dominio (estilo Clean Architecture):

```
SistemaEventos.slnx
├── SistemaEventos                     → Presentación (MVC)
├── SistemaEventos.Application         → Casos de uso, DTOs, interfaces, mapeos
├── SistemaEventos.Domain              → Entidades y reglas de negocio del dominio
├── SistemaEventos.Infrastructure      → EF Core, repositorios, migraciones
├── SistemaEventos.Tests               → Pruebas unitarias
└── SistemaEventos.IntegrationTests    → Pruebas de integración contra SQL Server
```

| Proyecto | Responsabilidad |
|----------|-----------------|
| **SistemaEventos** | Controladores, vistas, `Program.cs`, autenticación, seed del administrador inicial (`CrearAdministrador`), archivos estáticos. Coordina HTTP; no contiene lógica de negocio. |
| **SistemaEventos.Application** | Servicios de aplicación (`EventoServicio`, `UsuarioServicio`, `CompraServicio`, `SeleccionAsientosServicio`, `CatalogoServicio`), DTOs, interfaces de repositorio/servicio, perfiles AutoMapper y reglas de cupo (`CupoAsientos`). |
| **SistemaEventos.Domain** | Entidades `Usuario`, `Evento`, `Asiento`, `Compra`, `Boleto` y validaciones de dominio del evento (fecha futura, capacidad 1–100, precio ≥ 0). |
| **SistemaEventos.Infrastructure** | `ApplicationDbContext`, configuraciones Fluent API, repositorios concretos y migraciones EF Core. |
| **SistemaEventos.Tests** | Pruebas unitarias con dobles en memoria / repositorios falsos. |
| **SistemaEventos.IntegrationTests** | Pruebas reales contra SQL Server (concurrencia de compras y capacidad). |

Flujo de dependencias:

`Presentación → Application → Domain`  
`Infrastructure → Application / Domain`  
`Presentación → Infrastructure` (solo registro de DI y DbContext)

---

## Paquetes NuGet (versiones del código)

Valores tomados de los `.csproj` actuales:

### SistemaEventos

| Paquete | Versión |
|---------|---------|
| Microsoft.EntityFrameworkCore.Design | 10.0.14 |
| Microsoft.EntityFrameworkCore.SqlServer | 10.0.14 |
| System.Security.Cryptography.Pkcs | 10.0.13 |

### SistemaEventos.Application

| Paquete | Versión |
|---------|---------|
| AutoMapper | 16.3.0 |
| Microsoft.Extensions.Identity.Core | 10.0.14 |

### SistemaEventos.Infrastructure

| Paquete | Versión |
|---------|---------|
| Microsoft.EntityFrameworkCore.Design | 10.0.14 |
| Microsoft.EntityFrameworkCore.SqlServer | 10.0.14 |
| Microsoft.EntityFrameworkCore.Tools | 10.0.0 |
| System.Security.Cryptography.Pkcs | 10.0.13 |

### SistemaEventos.Tests

| Paquete | Versión |
|---------|---------|
| Microsoft.EntityFrameworkCore.InMemory | 10.0.14 |
| Microsoft.Extensions.Configuration | 10.0.14 |
| Microsoft.Extensions.Logging.Abstractions | 10.0.14 |
| Microsoft.NET.Test.Sdk | 17.14.1 |
| xunit | 2.9.3 |
| xunit.runner.visualstudio | 3.1.4 |

### SistemaEventos.IntegrationTests

| Paquete | Versión |
|---------|---------|
| Microsoft.Data.SqlClient | 6.1.7 |
| Microsoft.EntityFrameworkCore.SqlServer | 10.0.14 |
| Microsoft.NET.Test.Sdk | 17.14.1 |
| xunit | 2.9.3 |
| xunit.runner.visualstudio | 3.1.4 |

`SistemaEventos.Domain` no referencia paquetes NuGet externos.

---

## Principios SOLID y patrones implementados

### SOLID (aplicados en el código)

| Principio | Evidencia en el proyecto |
|-----------|--------------------------|
| **S — Responsabilidad única** | Controladores solo orquestan HTTP; servicios aplican reglas; repositorios acceden a datos; entidades concentran reglas de dominio del evento. |
| **O — Abierto/cerrado** | Los servicios dependen de interfaces; las pruebas sustituyen repositorios falsos sin modificar producción. |
| **L — Sustitución de Liskov** | Las implementaciones (`EventoRepository`, etc.) son intercambiables por cualquier clase que cumpla la interfaz registrada en DI. |
| **I — Segregación de interfaces** | Interfaces acotadas: `IEventoRepository`, `IUsuarioRepository`, `ICompraRepository`, `ICatalogoRepository` y sus servicios correspondientes. |
| **D — Inversión de dependencias** | `Program.cs` registra abstracciones (`IEventoServicio` → `EventoServicio`, etc.); los controladores reciben interfaces por constructor. |

### Patrones de diseño / arquitectónicos presentes

- **Arquitectura por capas / Clean Architecture** (Domain, Application, Infrastructure, Web).
- **Repository** (`*Repository` + interfaces en Application).
- **Inyección de dependencias** (contenedor de ASP.NET Core).
- **DTO** para transferencia entre capas, con **AutoMapper**.
- **MVC** (Model–View–Controller).
- **Resultado tipado** (`Respuesta<T>`, `ResultadoActualizacionEvento`, `ResultadoGuardadoCompra`) para comunicar éxito/rechazo sin excepciones de control de flujo.
- **Autenticación basada en cookies** con claims y roles.

---

## Funcionalidades

### Administrador (`[Authorize(Roles = "Administrador")]`)

- **Eventos** (`EventoController`): listado vía AJAX (DataTables), crear, actualizar y eliminar eventos; validación antiforgery en POST; capacidad entre 1 y 100; no se puede reducir la capacidad por debajo de la posición más alta vendida; no se elimina un evento con compras asociadas.
- **Usuarios** (`UsuarioController`): listar, crear (rol Administrador o Cliente), ver detalle, editar datos, cambiar rol, activar/desactivar y eliminar; protecciones para no auto-desasignarse el rol de administrador, no auto-desactivarse ni auto-eliminarse; no se elimina el último administrador activo ni usuarios con compras asociadas.

### Cliente / público

- **Catálogo** (`HomeController`): listado de próximos eventos y detalle con disponibilidad (anónimo).
- **Registro e inicio de sesión** (`LoginController`): registro público siempre como `Cliente`; login con cookie; cierre de sesión; página de acceso denegado.
- **Selección de asientos y compra** (`SeleccionController`): mapa 10×10 con cupo según capacidad; resumen; confirmación de compra **requiere autenticación**.
- **Mis boletos** (`BoletosController`): consulta de boletos del usuario autenticado (el identificador se toma de los claims, no de la URL).

### Comportamiento de cupo y concurrencia

- Numeración de asiento: `(fila - 1) * 10 + columna`.
- Compras y actualización de capacidad usan bloqueos SQL `UPDLOCK, ROWLOCK, HOLDLOCK` sobre el evento dentro de una transacción, para evitar sobreventa y estados inconsistentes bajo concurrencia.

---

## Instalación y ejecución desde cero

### 1. Clonar el repositorio

```bash
git clone https://github.com/eelizondogene-rgb/ProyectoFinal_ProgramacionAvanzada.git
cd ProyectoFinal_ProgramacionAvanzada
```

### 2. Configurar SQL Server

1. Instalar y arrancar una instancia de SQL Server.
2. Verificar que pueda conectarse con SQL Server Management Studio (SSMS) o Azure Data Studio.
3. Anotar el nombre del servidor, por ejemplo:
   - `localhost`
   - `.\SQLEXPRESS`
   - `(localdb)\MSSQLLocalDB`

### 3. Crear la base de datos

Existen **dos alternativas equivalentes**. Elija una.

#### Opción A — Script SQL (recomendada para entrega rápida)

1. Abrir `BD_SistemaEventos.sql` en SSMS.
2. Ejecutar el script completo.
3. El script crea la base `BD_SistemaEventos` (si no existe), las tablas y registra el historial de migraciones EF:
   - `20261031174252_InicialUsuarios`
   - `20261103012126_AgregarEventosAsientosComprasBoletos`
   - `20261130154511_CompletarDatosEvento`

#### Opción B — Migraciones Entity Framework Core

Desde la raíz de la solución:

```bash
dotnet ef database update ^
  --project SistemaEventos.Infrastructure ^
  --startup-project SistemaEventos
```

(En PowerShell puede usar `` ` `` como continuación de línea en lugar de `^`.)

La cadena de conexión se toma de la configuración del proyecto de inicio (`SistemaEventos`).

### 4. Configurar la cadena de conexión

El archivo versionado `SistemaEventos/appsettings.json` incluye una cadena genérica de ejemplo:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=localhost;Database=BD_SistemaEventos;Trusted_Connection=True;TrustServerCertificate=True;"
}
```

Para desarrollo local **sin modificar el repositorio**, use User Secrets o cree `appsettings.Development.json` a partir del ejemplo:

```bash
copy SistemaEventos\appsettings.Development.json.example SistemaEventos\appsettings.Development.json
```

Ajuste `Server=` según su instancia (el ejemplo usa `.\SQLEXPRESS`).  
`appsettings.Development.json` está en `.gitignore` y no debe subirse al repositorio.

### 5. Crear el administrador inicial (User Secrets)

El arranque ejecuta `CrearAdministrador.EjecutarAsync` **solo si** existen ambas claves de configuración y el correo aún no está registrado.

Desde la carpeta `SistemaEventos`:

```bash
dotnet user-secrets set "AdminSeed:Correo" "su.correo@ejemplo.com"
dotnet user-secrets set "AdminSeed:Contrasena" "SuClaveSegura1"
```

Reglas aplicadas por el seed:

- Correo válido y contraseña de **al menos 8 caracteres**.
- Si falta una de las dos claves, o son inválidas, el seed se omite (con mensaje en el log).
- Si el correo ya existe, **no** sobrescribe la contraseña ni el usuario.
- El usuario creado tiene rol `Administrador`, nombre `Administrador` y apellido `Sistema`.

> No incluya contraseñas reales en archivos del repositorio. Use siempre User Secrets o variables de entorno locales.

El proyecto declara `UserSecretsId`: `sistemaeventos-admin-seed-sc701`.

### 6. Ejecutar desde Visual Studio (HTTPS)

1. Abrir `SistemaEventos.slnx` en Visual Studio.
2. Establecer **SistemaEventos** como proyecto de inicio.
3. Seleccionar el perfil **https** (`Properties/launchSettings.json`):
   - HTTPS: `https://localhost:7112`
   - HTTP: `http://localhost:5087`
4. Ejecutar (F5 o Ctrl+F5).
5. Aceptar el certificado de desarrollo si Visual Studio lo solicita.
6. Iniciar sesión con el correo configurado en `AdminSeed:Correo`.

Desde terminal:

```bash
cd SistemaEventos
dotnet run --launch-profile https
```

---

## Pruebas

### Pruebas unitarias (`SistemaEventos.Tests`)

Cubren, entre otros:

- Seed de administrador (`CrearAdministradorPruebas`)
- Actualización de eventos y rechazo por capacidad (`EventoServicioActualizacionPruebas`)
- Capacidad mínima según asientos vendidos (`CupoAsientosCapacidadMinimaPruebas`)
- Catálogo y mis boletos (`CatalogoServicioPruebas`)
- Selección de asientos (`SeleccionAsientosServicioPruebas`)
- Confirmación de compra (`CompraServicioPruebas`)

Ejecución:

```bash
dotnet test SistemaEventos.Tests\SistemaEventos.Tests.csproj
```

No requieren SQL Server (usan InMemory / dobles).

### Pruebas de integración (`SistemaEventos.IntegrationTests`)

Requieren SQL Server y la variable de entorno:

```text
SISTEMAEVENTOS_TEST_CONNECTION
```

Si la variable no está definida, las pruebas se **omiten** (`RequiereSqlServerAttribute`), no fallan.

Escenarios cubiertos:

- Rechazo/permiso al reducir capacidad con asientos vendidos.
- Concurrencia compra + reducción de capacidad.
- Dos compras del mismo asiento: solo una se guarda.
- Capacidad acumulada con boleto histórico y compras en paralelo.

Las clases de integración se agrupan en la colección `SqlServerIntegracion` con `DisableParallelization = true` para evitar interferencia entre limpiezas globales.

Ejemplo en PowerShell (use una base de datos **de prueba**, nunca la de producción académica compartida sin cuidado):

```powershell
$env:SISTEMAEVENTOS_TEST_CONNECTION = "Server=localhost;Database=BD_SistemaEventos_Tests;Trusted_Connection=True;TrustServerCertificate=True;"
dotnet test SistemaEventos.IntegrationTests\SistemaEventos.IntegrationTests.csproj
```

> La cadena de pruebas no se guarda en el repositorio.

---

## Consideraciones de seguridad

- Contraseñas almacenadas con `PasswordHasher<Usuario>` (no en texto plano).
- Autenticación por cookie: `HttpOnly`, `SecurePolicy = Always`, `SameSite = Lax`, expiración de 2 horas.
- Autorización por roles en controladores administrativos; compra y mis boletos exigen usuario autenticado.
- Tokens antiforgery (`ValidateAntiForgeryToken`) en POST de login, registro, eventos, usuarios y selección/compra.
- Seed del administrador solo mediante configuración externa (User Secrets); omitido si no hay claves.
- `appsettings.Development.json` ignorado por Git; ejemplo portable en `appsettings.Development.json.example`.
- El identificador de usuario para mis boletos y confirmación de compra se obtiene de los claims de la cookie, no de parámetros manipulables de la URL.
- Redirección HTTPS (`UseHttpsRedirection`) y HSTS fuera de Development.
- Validación de capacidad y asientos en servicio y repositorio, con bloqueos transaccionales para reducir condiciones de carrera.
- El registro público fija el rol `Cliente`; solo un administrador puede crear otros administradores.

---

## Estructura rápida de la solución

| Elemento | Ubicación |
|----------|-----------|
| Script de base de datos | `BD_SistemaEventos.sql` |
| Cadena de conexión (plantilla) | `SistemaEventos/appsettings.json` |
| Ejemplo Development | `SistemaEventos/appsettings.Development.json.example` |
| Migraciones EF | `SistemaEventos.Infrastructure/Migrations/` |
| Seed administrador | `SistemaEventos/CrearAdministrador.cs` |

---

## Notas para el profesor

1. Tras clonar, cree la base con el script SQL o con `dotnet ef database update`.
2. Configure User Secrets para el administrador inicial.
3. Ejecute el perfil **https** del proyecto `SistemaEventos`.
4. Las pruebas unitarias deben pasar sin SQL Server; las de integración requieren `SISTEMAEVENTOS_TEST_CONNECTION`.
5. No se incluyen contraseñas ni cadenas privadas en el repositorio.
