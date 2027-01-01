# Nakama

Nakama es un sistema interno para organizar proyectos, etapas y tareas de un equipo en un solo lugar. Está pensado para que las personas administradoras configuren el trabajo y tengan visibilidad operativa, mientras que los colaboradores se concentran en las tareas que les han sido asignadas.

## ¿Qué problema resuelve?

Centraliza el ciclo de trabajo de un proyecto: desde crear su estructura y asignar responsables hasta controlar bloqueos, revisiones, evidencias y cierre. Así se evita depender de conversaciones dispersas para saber quién hace qué, en qué etapa está una tarea o qué necesita atención.

## Funcionalidades principales

- Proyectos con etapas ordenadas, miembros y estados de ciclo de vida.
- Tareas con prioridad, vencimiento, responsables, subtareas y control de versión para cambios concurrentes.
- Flujo de trabajo: pendiente, en progreso, bloqueada, en revisión y completada.
- Dependencias entre tareas y bloqueos que restauran el estado anterior cuando se resuelven.
- Comentarios, adjuntos privados y registro de actividad inmutable por proyecto y tarea.
- Notificaciones dentro de la aplicación y preferencias por tipo de evento.
- Dashboard administrativo para identificar proyectos, tareas prioritarias, bloqueos y trabajo en revisión.
- Vista **Mi trabajo** que abre con las tareas activas asignadas y permite consultar otras mediante filtros.

## Roles

| Rol | Qué puede hacer |
| --- | --- |
| **Admin** | Crear y administrar proyectos, etapas, equipo y tareas; asignar responsables; revisar, solicitar cambios y completar tareas; consultar el Dashboard. |
| **Collaborator** | Consultar sus proyectos y tareas asignadas; iniciar trabajo, gestionar subtareas, comentar, adjuntar archivos, reportar o resolver bloqueos y enviar tareas a revisión. |

Las autorizaciones se validan también en la API: un usuario no puede actuar como otra persona ni acceder a proyectos de los que no forma parte.

## Recorrido habitual

1. Un Admin crea el proyecto, define las etapas y agrega al equipo.
2. El Admin crea tareas y asigna responsables.
3. El Collaborator trabaja desde **Mi trabajo**, registra avances y envía la tarea a revisión.
4. El Admin aprueba la tarea o solicita cambios.
5. El historial y las notificaciones conservan la trazabilidad del proceso.

## Arquitectura

| Componente | Tecnología | Responsabilidad |
| --- | --- | --- |
| Cliente web | Vue 3, Vite, Vue Router y Pinia | Interfaz, sesión y flujos de trabajo. |
| API | ASP.NET Core / .NET 10 | Reglas de negocio, autorización, concurrencia y endpoints. |
| Persistencia | PostgreSQL con EF Core | Proyectos, tareas, usuarios, auditoría y notificaciones. |
| Seguridad | JWT, cookie HttpOnly en Production y CSRF | Protección de sesión y mutaciones autenticadas. |

## Inicio rápido local

Para evaluar Nakama con un proyecto y tres cuentas sintéticas, usa PowerShell 7, .NET 10 con `dotnet-ef`, Node y PostgreSQL local. Inicia la demostración en dos terminales desde la raíz:

```powershell
.\scripts\Start-NakamaLocalDemo.ps1 Api
```

```powershell
.\scripts\Start-NakamaLocalDemo.ps1 Frontend
```

Abre `http://localhost:5511`. La terminal de la API indica dónde quedaron las credenciales generadas para Ana (administradora), Diego (colaborador) y Lucía (sin acceso al proyecto de muestra). El script usa `ConnectionStrings__NakamaDemoDatabase` o una conexión PostgreSQL local de los secretos de desarrollo y crea una base dedicada. Para recorrer las tareas y el historial, usa la [guía del piloto](docs/operations/pilot-smoke-test.md).

### Avisos de escritorio

El contador de la pestaña consulta las notificaciones sin leer aun cuando los avisos de escritorio estén desactivados. Para habilitar Web Push, aplica las migraciones del backend y configura una pareja VAPID persistente en los secretos de la API. Puedes generarla con `npx web-push generate-vapid-keys`. Usa las variables `WebPush__PublicKey`, `WebPush__PrivateKey` y `WebPush__Subject` en el entorno del backend. El contacto VAPID debe ser una dirección `mailto:` o una URL HTTPS. En desarrollo puedes usar las claves equivalentes `WebPush:PublicKey`, `WebPush:PrivateKey` y `WebPush:Subject` de `dotnet user-secrets`.

Abre **Notificaciones → Activar avisos en este equipo** desde un navegador compatible en HTTPS o en localhost. Los avisos de escritorio cubren asignaciones, solicitudes de revisión o de cambios y bloqueos reportados, según las preferencias del destinatario. Si el navegador permite avisos pero Web Push no está disponible, Nakama puede avisar mientras la pestaña siga abierta y lo indica en Preferencias. Los mensajes contienen categorías genéricas y abren la tarea con los permisos vigentes. El cierre de sesión explícito desactiva la entrega vinculada a esa sesión. Si reemplazas las claves VAPID, vuelve a activar los avisos en cada navegador.

### Desarrollo sin los datos de demostración

1. Configura PostgreSQL, JWT y el primer administrador siguiendo [Configuración local](#configuración-local) y [Autenticación en Development](#authentication-development-setup).
2. Inicia la API en `http://localhost:5000`:

   ```powershell
   dotnet run --project src/backend/Nakama.Api
   ```

3. En otra terminal, inicia el cliente web:

   ```powershell
   cd src/frontend
   $env:VITE_API_BASE_URL = 'http://localhost:5000'
   npm ci
   npm run dev
   ```

4. Abre `http://localhost:5173` e ingresa con una cuenta de Development.

Para datos de demostración reproducibles y un recorrido completo de aceptación, consulta [datos UAT](docs/operations/pilot-test-data.md) y el [smoke test del piloto](docs/operations/pilot-smoke-test.md).

## Operaciones

Para el piloto interno consulte [despliegue](docs/operations/deployment.md), el [despliegue genérico con contenedores](docs/operations/container-deployment.md), [backup y restore](docs/operations/backup-restore.md), el [smoke test](docs/operations/pilot-smoke-test.md), los [datos UAT](docs/operations/pilot-test-data.md), el [registro de hallazgos](docs/operations/pilot-findings.md) y las [notas MVP RC1](docs/releases/mvp-rc1.md). Production requiere configuración externa para PostgreSQL, JWT, CORS y almacenamiento persistente de adjuntos.

En una instalación Production nueva, aplique primero las migraciones y luego cree el único primer Admin de forma explícita con `dotnet run --project src/backend/Nakama.Provisioning -- create-first-admin --name "Administrador" --email "admin@nakama.local"`. El comando imprime una contraseña temporal una sola vez; guárdela en un gestor de contraseñas. No configure `DevelopmentBootstrap` para Production.

El rate limiting de autenticación comparte contadores en PostgreSQL (10 intentos por IP/cuenta, 30 por cuenta y 300 por IP en ventanas de 60 segundos por defecto). Para Railway, aplique la migración `AddDistributedLoginRateLimit` y configure el modo de proxy según la [guía de contenedores](docs/operations/container-deployment.md#railway-migración-antes-de-activar-la-api). Los límites son configurables para redes corporativas compartidas.

## Frontend Vue

El cliente web está en `src/frontend/` y usa Vue 3, Vite, Vue Router y Pinia.
Para instalación y build reproducibles use Node 24.15.0 (definido en `src/frontend/.nvmrc`); el rango compatible se declara en `src/frontend/package.json`.

```powershell
cd src/frontend
$env:VITE_API_BASE_URL = 'http://localhost:5000'
npm ci
npm run dev
```

`VITE_API_BASE_URL` configura la URL de la API. El ejemplo de localhost es para Development. Vite también lee los archivos `.env` de la raíz del repositorio. El build exige una URL HTTPS válida y detiene la compilación si falta o no cumple el formato.
Inicie antes la API con las credenciales JWT y PostgreSQL indicadas más abajo. En desarrollo, la API acepta por CORS `http://localhost:5173`; puede modificar `Cors:AllowedOrigins` si usa otro origen.

El login consume `POST /api/auth/login` y la restauración de sesión verifica siempre `GET /api/auth/me`. En Production la API entrega la sesión mediante una cookie `HttpOnly` y el frontend mantiene el estado de la sesión en memoria. Las mutaciones autenticadas incluyen un token CSRF ligado a esa sesión. Cerrar sesión revoca esa sesión en el servidor. Cambiar la contraseña o desactivar la cuenta invalida sus sesiones anteriores.

Los Admin pueden configurar el trabajo desde **Proyectos**: crear un proyecto, definir sus etapas y equipo, y luego crear/organizar las tareas desde el tablero. Todas las mutaciones vuelven a consultar la API para respetar la concurrencia del backend.

Los Collaborator trabajan desde **Mi trabajo**, que consume `GET /api/me/work`. El endpoint usa el usuario del JWT, devuelve sólo sus tareas no terminales por defecto y entrega una página de resúmenes con proyecto, etapa, progreso, dependencias y bloqueos. No necesita ni acepta un `userId`.

Los Admin inician en **Dashboard** (`/dashboard`). La vista consume exclusivamente `GET /api/admin/dashboard`: un read-model Admin-only que devuelve el resumen de tareas no terminales, progreso por proyecto y hasta 15 tareas priorizadas para atención. El endpoint usa `IClock` para vencimientos, no produce ActivityLog ni Notifications, y ejecuta consultas proyectadas y agrupadas más un único lote de responsables; nunca consulta por proyecto o tarea dentro de un bucle. `activeProjects` cuenta sólo proyectos `Active`; la lista conserva el estado de todos los proyectos y el progreso es `Completed / Total` de tareas, sin subtareas ni porcentajes persistidos.

Estructura principal del frontend:

- `src/app`: router, store de autenticación, cliente API y layout.
- `src/modules`: pantallas de autenticación, proyectos, tareas y Mi trabajo.
- `src/shared`: componentes de estado, tarjetas, badges y estilos base.

## Configuración local

La API lee PostgreSQL desde `ConnectionStrings:NakamaDatabase`. Para desarrollo local:

```powershell
dotnet user-secrets set "ConnectionStrings:NakamaDatabase" "Host=localhost;Port=5432;Database=nakama;Username=postgres;Password=<secret>" --project src/backend/Nakama.Api
dotnet user-secrets set "ConnectionStrings:NakamaTestDatabase" "Host=localhost;Port=5432;Database=nakama_test;Username=postgres;Password=<secret>" --project src/backend/Nakama.Api
dotnet ef database update --project src/backend/Nakama.Api --startup-project src/backend/Nakama.Api
dotnet run --project src/backend/Nakama.Api
```

Como alternativa, configure la variable de entorno `ConnectionStrings__NakamaDatabase`.

## Authentication development setup

JWT uses `Authentication:Jwt:Issuer`, `Audience` and `AccessTokenMinutes` from `appsettings.json`. Set the signing key outside the repository before starting the API:

```powershell
dotnet user-secrets set "Authentication:Jwt:SigningKey" "<long-random-secret>" --project src/backend/Nakama.Api
```

For a fresh development database, configure the first administrator in the local secret store before the first start:

```powershell
dotnet user-secrets set "DevelopmentBootstrap:Admin:Email" "admin@nakama.local" --project src/backend/Nakama.Api
dotnet user-secrets set "DevelopmentBootstrap:Admin:FullName" "Development Administrator" --project src/backend/Nakama.Api
dotnet user-secrets set "DevelopmentBootstrap:Admin:Password" "<password-with-at-least-8-characters>" --project src/backend/Nakama.Api
dotnet ef database update --project src/backend/Nakama.Api --startup-project src/backend/Nakama.Api
dotnet run --project src/backend/Nakama.Api
```

`dotnet run` uses the Development launch profile and listens on `http://localhost:5000`, matching the frontend example configuration. The bootstrap creates an admin only when the database has none, and is disabled outside Development.

Use `POST /api/auth/login` with `{ "email": "...", "password": "..." }` and `GET /api/auth/me` to restore the authenticated session. In Production the browser receives an HttpOnly cookie and must send the `X-Nakama-Csrf` value returned by login or `/me` for authenticated mutations. User creation requires an Admin session and a password of at least eight characters.

Los actores de Projects, Tasks, Blockers, Subtasks, Dependencies, Comments y Activity se toman exclusivamente de la sesión autenticada; las solicitudes no aceptan `createdByUserId`, reporter IDs ni actor IDs. Los cambios concurrentes se protegen con `Version` y devuelven `409` cuando corresponde.

Las dependencias sólo se satisfacen cuando su prerrequisito está `Completed`; los blockers son independientes y restauran el estado anterior al resolver el último bloqueo. Activity es auditoría inmutable, no event sourcing; sus feeds están disponibles en `/api/projects/{projectId}/activity` y `/api/tasks/{taskId}/activity`.

`GET /health/live` comprueba sólo que el proceso está disponible. `GET /health/ready` comprueba además PostgreSQL; `GET /health` conserva ese comportamiento de readiness por compatibilidad. En Development, el documento OpenAPI queda disponible en `/openapi/v1.json`.

En Development, configure `Attachments:StoragePath` (por defecto `App_Data/attachments`, relativo a la API) y `Attachments:MaxFileSizeBytes` (por defecto 10 MB). La carpeta se crea al primer upload, no se sirve públicamente y las descargas autorizadas pasan por la API.

## Pruebas locales

Use una base dedicada para `ConnectionStrings:NakamaTestDatabase`. La suite elimina y recrea esa base, por lo que el usuario de pruebas necesita permisos para hacerlo. El [workflow de CI](.github/workflows/ci.yml) usa PostgreSQL 17.

En Windows con Docker instalado en WSL, inicie PostgreSQL en una terminal de WSL y déjela abierta durante las pruebas. El contenedor publica el puerto `55432` solo en localhost y se elimina al detenerlo. La contraseña del ejemplo es exclusiva de este contenedor temporal.

```bash
docker run --rm --name nakama-tests \
  -e POSTGRES_DB=nakama_test -e POSTGRES_PASSWORD=nakama-test-local \
  -p 127.0.0.1:55432:5432 postgres:17-alpine
```

En otra terminal de WSL, ejecute `docker exec nakama-tests pg_isready -h 127.0.0.1 -U postgres` y espere a que acepte conexiones. Desde PowerShell, en la raíz del repositorio, ejecute las pruebas del backend y verifique que no haya omisiones.

```powershell
$env:ConnectionStrings__NakamaTestDatabase = 'Host=127.0.0.1;Port=55432;Database=nakama_test;Username=postgres;Password=nakama-test-local'
dotnet test Nakama.sln --configuration Release
Remove-Item Env:ConnectionStrings__NakamaTestDatabase
```

Ejecute `npm test` en `src/frontend` después de instalar sus dependencias con `npm ci`. Al terminar, detenga el contenedor con `Ctrl+C` en la terminal de WSL.
