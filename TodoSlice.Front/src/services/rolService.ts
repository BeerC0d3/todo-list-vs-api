import { api } from './http';
import type {
  AssignPermisosRequest,
  CreateRolRequest,
  PermisosPorModulo,
  RolItem,
  UpdateRolRequest,
} from '@/types/api';

export const rolService = {
  async listPermisos(): Promise<PermisosPorModulo[]> {
    const { data } = await api.get<PermisosPorModulo[]>('/api/permisos');
    return data;
  },

  async listRoles(): Promise<RolItem[]> {
    const { data } = await api.get<RolItem[]>('/api/roles');
    return data;
  },

  async createRol(payload: CreateRolRequest): Promise<RolItem> {
    const { data } = await api.post<RolItem>('/api/roles', payload);
    return data;
  },

  async updateRol(id: string, payload: UpdateRolRequest): Promise<RolItem> {
    const { data } = await api.put<RolItem>(`/api/roles/${id}`, payload);
    return data;
  },

  async assignPermisos(id: string, payload: AssignPermisosRequest): Promise<void> {
    await api.put(`/api/roles/${id}/permisos`, payload);
  },

  async deleteRol(id: string): Promise<void> {
    await api.delete(`/api/roles/${id}`);
  },
};
