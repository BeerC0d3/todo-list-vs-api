// Constantes de permisos sincronizadas con TodoSlice.Api/Common/Auth/Permissions.cs
export const PERMISSIONS = {
  TODOS: {
    READ: 'todos:leer',
    CREATE: 'todos:crear',
    UPDATE: 'todos:actualizar',
    DELETE: 'todos:eliminar',
    READ_ALL: 'todos:leer-todos',
  },
  ROLES: {
    MANAGE: 'roles:gestionar',
  },
  USERS: {
    READ: 'usuarios:leer',
    MANAGE: 'usuarios:gestionar',
  },
} as const;

export type PermissionCode =
  | (typeof PERMISSIONS.TODOS)[keyof typeof PERMISSIONS.TODOS]
  | (typeof PERMISSIONS.ROLES)[keyof typeof PERMISSIONS.ROLES]
  | (typeof PERMISSIONS.USERS)[keyof typeof PERMISSIONS.USERS];

// Modelo estándar de errores ProblemDetails retornado por ResultExtensions.ToProblemDetails()
export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  errorCode?: string;
  errors?: Record<string, string[]>;
}

export interface PaginatedList<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasNextPage: boolean;
  hasPreviousPage: boolean;
}

// --- AUTH ---
export interface LoginRequest {
  email: string;
  password: string;
}

export interface RegisterRequest {
  nombre: string;
  email: string;
  password: string;
}

export interface AuthResponse {
  accessToken: string;
  refreshToken: string;
  accessTokenExpiraEnUtc: string;
  refreshTokenExpiraEnUtc: string;
}

// --- USUARIOS ---
export interface UserProfile {
  id: string;
  nombre: string;
  email: string;
  activo: boolean;
  rolId: string;
  rolNombre: string;
  permisos: string[];
  fechaCreacionUtc: string;
  fechaActualizacionUtc: string | null;
}

export interface UsuarioListItem {
  id: string;
  nombre: string;
  email: string;
  activo: boolean;
  rolId: string;
  rolNombre: string;
  fechaCreacionUtc: string;
  fechaActualizacionUtc: string | null;
}

export interface UsuarioDetail extends UsuarioListItem {
  permisos: string[];
}

export interface CreateUsuarioRequest {
  nombre: string;
  email: string;
  password: string;
  rolId: string;
  activo: boolean;
}

export interface UpdateUsuarioRequest {
  nombre: string;
  email: string;
}

export interface AssignRolRequest {
  rolId: string;
}

export interface ToggleUsuarioStatusResponse {
  id: string;
  activo: boolean;
  fechaActualizacionUtc: string | null;
}

export interface AssignRolResponse {
  usuarioId: string;
  rolId: string;
  rolNombre: string;
  fechaActualizacionUtc: string | null;
}

// --- ROLES Y PERMISOS ---
export interface PermisoItem {
  id: string;
  codigo: string;
  descripcion: string | null;
}

export interface PermisosPorModulo {
  modulo: string;
  permisos: PermisoItem[];
}

export interface RolItem {
  id: string;
  nombre: string;
  descripcion: string | null;
  esSistema: boolean;
  fechaCreacionUtc: string;
  cantidadUsuarios: number;
  permisos: string[];
}

export interface CreateRolRequest {
  nombre: string;
  descripcion: string | null;
}

export interface UpdateRolRequest {
  nombre: string;
  descripcion: string | null;
}

export interface AssignPermisosRequest {
  permisoIds: string[];
}

// --- TODOS ---
export interface TodoItem {
  id: string;
  titulo: string;
  descripcion: string | null;
  estaCompletada: boolean;
  fechaCreacionUtc: string;
  fechaActualizacionUtc: string | null;
}

export interface TodoAdminItem extends TodoItem {
  usuarioId: string;
  usuarioNombre: string;
  usuarioEmail: string;
}

export interface CreateTodoRequest {
  titulo: string;
  descripcion: string | null;
}

export interface UpdateTodoRequest {
  titulo: string;
  descripcion: string | null;
}

export interface ToggleTodoStatusResponse {
  id: string;
  estaCompletada: boolean;
  fechaActualizacionUtc: string | null;
}
