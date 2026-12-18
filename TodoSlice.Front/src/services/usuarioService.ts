import { api } from './http';
import type {
  AssignRolRequest,
  AssignRolResponse,
  CreateUsuarioRequest,
  PaginatedList,
  ToggleUsuarioStatusResponse,
  UpdateUsuarioRequest,
  UserProfile,
  UsuarioDetail,
  UsuarioListItem,
} from '@/types/api';

export interface ListUsuariosParams {
  activo?: boolean | null;
  rolId?: string | null;
  search?: string;
  page?: number;
  pageSize?: number;
}

export const usuarioService = {
  async getMe(): Promise<UserProfile> {
    const { data } = await api.get<UserProfile>('/api/usuarios/me');
    return data;
  },

  async list(params: ListUsuariosParams = {}): Promise<PaginatedList<UsuarioListItem>> {
    const query: Record<string, string | number | boolean> = {
      page: params.page ?? 1,
      pageSize: params.pageSize ?? 10,
    };
    if (typeof params.activo === 'boolean') query.activo = params.activo;
    if (params.rolId) query.rolId = params.rolId;
    if (params.search?.trim()) query.search = params.search.trim();

    const { data } = await api.get<PaginatedList<UsuarioListItem>>('/api/admin/usuarios', {
      params: query,
    });
    return data;
  },

  async getById(id: string): Promise<UsuarioDetail> {
    const { data } = await api.get<UsuarioDetail>(`/api/admin/usuarios/${id}`);
    return data;
  },

  async create(payload: CreateUsuarioRequest): Promise<UsuarioListItem> {
    const { data } = await api.post<UsuarioListItem>('/api/admin/usuarios', payload);
    return data;
  },

  async update(id: string, payload: UpdateUsuarioRequest): Promise<void> {
    await api.put(`/api/admin/usuarios/${id}`, payload);
  },

  async assignRole(id: string, payload: AssignRolRequest): Promise<AssignRolResponse> {
    const { data } = await api.patch<AssignRolResponse>(`/api/admin/usuarios/${id}/rol`, payload);
    return data;
  },

  async toggleStatus(id: string): Promise<ToggleUsuarioStatusResponse> {
    const { data } = await api.patch<ToggleUsuarioStatusResponse>(
      `/api/admin/usuarios/${id}/estado`,
    );
    return data;
  },
};
