# TodoSlice.Front (Quasar / Vue 3 + TypeScript)

Frontend oficial para `TodoSlice.Api`, construido con **Quasar Framework v2**, **Vue 3**, **TypeScript**, **Pinia**, **Vue Router** y **Axios**.

## Requisitos

- **Node.js** 18+ (recomendado 20 LTS o 22 LTS) y **npm**
- Backend `TodoSlice.Api` corriendo en `http://localhost:5113` (configurable en `.env`)

## Instalación y ejecución

```bash
cd TodoSlice.Front
npm install
npm run dev
```

La aplicación quedará disponible en `http://localhost:9000` y redirige automáticamente `/api/*` hacia `http://localhost:5113` mediante el proxy de Vite (evitando problemas de CORS en desarrollo).

## Compilación para producción

```bash
npm run build
```

## Funcionalidades implementadas

- **Autenticación y sesión persistente**:
  - `POST /api/auth/login` y `POST /api/auth/register`
  - Rotación automática de Refresh Token (`POST /api/auth/refresh`) tanto de forma proactiva (60s antes de expirar el Access Token) como reactiva (ante respuestas `401` con mutex para peticiones concurrentes), evitando que el usuario tenga que volver a ingresar credenciales.
  - Revocación explícita (`POST /api/auth/revoke`) al cerrar sesión y sincronización entre pestañas.
- **Seguridad y protección de rutas**:
  - Guardias globales (`beforeEach`) que bloquean rutas protegidas si no hay sesión válida y validan permisos granulares (`meta.permission`), redirigiendo a `/acceso-denegado` cuando falta un permiso.
- **Módulos completos del backend**:
  - **Dashboard** con diseño inspirado en Sahara UI (sidebar rojo `#E30613`, tipografía Poppins, tarjetas blancas redondeadas, anillo multicolor, barras de progreso y panel derecho de tareas pendientes con acciones rápidas).
  - **Mis Tareas** (`/todos`): listado paginado, búsqueda, filtro por estado, detalle, creación, edición, alternar estado y eliminación.
  - **Todas las Tareas** (`/admin/todos`): vista global filtrable por usuario, estado y texto.
  - **Perfil** (`/perfil`): perfil actual, permisos asignados, estado de expiración de tokens, rotación manual y revocación.
  - **Usuarios** (`/admin/usuarios`): listado paginado, filtros, detalle con permisos, edición, asignación de rol y activar/desactivar cuenta.
  - **Roles y Permisos** (`/admin/roles`): CRUD de roles, catálogo de permisos agrupados por módulo y asignación de permisos con aviso de revocación.
