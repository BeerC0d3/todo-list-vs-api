import { api, rawHttp } from './http';
import type { AuthResponse, LoginRequest, RegisterRequest } from '@/types/api';

export const authService = {
  async login(payload: LoginRequest): Promise<AuthResponse> {
    const { data } = await rawHttp.post<AuthResponse>('/api/auth/login', payload);
    return data;
  },

  async register(payload: RegisterRequest): Promise<AuthResponse> {
    const { data } = await rawHttp.post<AuthResponse>('/api/auth/register', payload);
    return data;
  },

  async refresh(refreshToken: string): Promise<AuthResponse> {
    const { data } = await rawHttp.post<AuthResponse>('/api/auth/refresh', { refreshToken });
    return data;
  },

  async revoke(refreshToken: string): Promise<void> {
    await api.post('/api/auth/revoke', { refreshToken });
  },
};
