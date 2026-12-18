import axios, { type AxiosError, type InternalAxiosRequestConfig } from 'axios';
import type { AuthResponse, ProblemDetails } from '@/types/api';
import {
  clearSession,
  isAccessTokenExpiringSoon,
  isRefreshTokenValid,
  loadSession,
  saveSession,
  type StoredSession,
} from './tokenStorage';

interface RetriableRequestConfig extends InternalAxiosRequestConfig {
  _retry?: boolean;
}

const baseURL = import.meta.env.VITE_API_BASE_URL || '';

// Cliente limpio sin interceptores de refresh (para login, register y refresh)
export const rawHttp = axios.create({
  baseURL,
  headers: { 'Content-Type': 'application/json' },
  timeout: 20_000,
});

// Cliente autenticado principal con rotación automática de refresh token
export const api = axios.create({
  baseURL,
  headers: { 'Content-Type': 'application/json' },
  timeout: 20_000,
});

type SessionUpdatedCallback = (session: StoredSession) => void;
type SessionExpiredCallback = (reason?: string) => void;

let onSessionUpdated: SessionUpdatedCallback | null = null;
let onSessionExpired: SessionExpiredCallback | null = null;
let inFlightRefresh: Promise<StoredSession> | null = null;

export function registerHttpAuthCallbacks(callbacks: {
  onUpdated: SessionUpdatedCallback;
  onExpired: SessionExpiredCallback;
}): void {
  onSessionUpdated = callbacks.onUpdated;
  onSessionExpired = callbacks.onExpired;
}

/**
 * Ejecuta POST /api/auth/refresh con exclusión mutua (mutex):
 * si llegan múltiples peticiones 401 al mismo tiempo, todas esperan la misma
 * rotación para evitar reusar un refresh token ya revocado.
 */
export async function refreshSessionOnce(): Promise<StoredSession> {
  if (inFlightRefresh) {
    return inFlightRefresh;
  }

  const current = loadSession();
  if (!current || !isRefreshTokenValid(current)) {
    clearSession();
    throw new Error('Refresh token ausente o expirado.');
  }

  inFlightRefresh = rawHttp
    .post<AuthResponse>('/api/auth/refresh', {
      refreshToken: current.refreshToken,
    })
    .then(({ data }) => {
      const updated = saveSession(data);
      onSessionUpdated?.(updated);
      return updated;
    })
    .catch((err: AxiosError<ProblemDetails>) => {
      clearSession();
      const reason =
        err.response?.data?.detail ||
        'Tu sesión expiró o fue revocada. Por favor, inicia sesión nuevamente.';
      onSessionExpired?.(reason);
      throw err;
    })
    .finally(() => {
      inFlightRefresh = null;
    });

  return inFlightRefresh;
}

// Request interceptor: adjunta Bearer y refresca proactivamente si expira pronto
api.interceptors.request.use(async (config: RetriableRequestConfig) => {
  const url = config.url || '';
  const isAuthEndpoint =
    url.includes('/api/auth/login') ||
    url.includes('/api/auth/register') ||
    url.includes('/api/auth/refresh');

  if (isAuthEndpoint) {
    return config;
  }

  let session = loadSession();

  // Si el access token está por expirar en <= 30s y el refresh token es válido, rotarlo antes de enviar
  if (
    session &&
    !url.includes('/api/auth/revoke') &&
    isAccessTokenExpiringSoon(session, 30_000) &&
    isRefreshTokenValid(session)
  ) {
    try {
      session = await refreshSessionOnce();
    } catch {
      return Promise.reject(new Error('Sesión expirada.'));
    }
  }

  if (session?.accessToken) {
    config.headers.set('Authorization', `Bearer ${session.accessToken}`);
  }

  return config;
});

// Response interceptor: ante 401 intenta rotar refresh token y reintenta la petición original
api.interceptors.response.use(
  (response) => response,
  async (error: AxiosError<ProblemDetails>) => {
    const originalRequest = error.config as RetriableRequestConfig | undefined;
    const status = error.response?.status;
    const url = originalRequest?.url || '';

    const isAuthEndpoint =
      url.includes('/api/auth/login') ||
      url.includes('/api/auth/register') ||
      url.includes('/api/auth/refresh') ||
      url.includes('/api/auth/revoke');

    if (status === 401 && originalRequest && !originalRequest._retry && !isAuthEndpoint) {
      originalRequest._retry = true;
      try {
        const refreshed = await refreshSessionOnce();
        originalRequest.headers.set('Authorization', `Bearer ${refreshed.accessToken}`);
        return api(originalRequest);
      } catch (refreshError) {
        return Promise.reject(refreshError);
      }
    }

    return Promise.reject(error);
  },
);
