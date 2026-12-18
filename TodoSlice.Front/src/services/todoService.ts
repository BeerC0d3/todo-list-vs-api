import { api } from './http';
import type {
  CreateTodoRequest,
  PaginatedList,
  TodoAdminItem,
  TodoItem,
  ToggleTodoStatusResponse,
  UpdateTodoRequest,
} from '@/types/api';

export interface ListTodosParams {
  completada?: boolean | null;
  search?: string;
  page?: number;
  pageSize?: number;
}

export interface ListTodosAdminParams extends ListTodosParams {
  usuarioId?: string | null;
}

export const todoService = {
  async listMine(params: ListTodosParams = {}): Promise<PaginatedList<TodoItem>> {
    const query: Record<string, string | number | boolean> = {
      page: params.page ?? 1,
      pageSize: params.pageSize ?? 10,
    };
    if (typeof params.completada === 'boolean') query.completada = params.completada;
    if (params.search?.trim()) query.search = params.search.trim();

    const { data } = await api.get<PaginatedList<TodoItem>>('/api/todos', { params: query });
    return data;
  },

  async getById(id: string): Promise<TodoItem> {
    const { data } = await api.get<TodoItem>(`/api/todos/${id}`);
    return data;
  },

  async create(payload: CreateTodoRequest): Promise<TodoItem> {
    const { data } = await api.post<TodoItem>('/api/todos', payload);
    return data;
  },

  async update(id: string, payload: UpdateTodoRequest): Promise<TodoItem> {
    const { data } = await api.put<TodoItem>(`/api/todos/${id}`, payload);
    return data;
  },

  async toggleStatus(id: string): Promise<ToggleTodoStatusResponse> {
    const { data } = await api.patch<ToggleTodoStatusResponse>(`/api/todos/${id}/estado`);
    return data;
  },

  async remove(id: string): Promise<void> {
    await api.delete(`/api/todos/${id}`);
  },

  async listAdmin(params: ListTodosAdminParams = {}): Promise<PaginatedList<TodoAdminItem>> {
    const query: Record<string, string | number | boolean> = {
      page: params.page ?? 1,
      pageSize: params.pageSize ?? 10,
    };
    if (params.usuarioId) query.usuarioId = params.usuarioId;
    if (typeof params.completada === 'boolean') query.completada = params.completada;
    if (params.search?.trim()) query.search = params.search.trim();

    const { data } = await api.get<PaginatedList<TodoAdminItem>>('/api/admin/todos', {
      params: query,
    });
    return data;
  },
};
