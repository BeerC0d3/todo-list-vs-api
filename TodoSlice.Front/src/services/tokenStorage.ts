import type { AuthResponse } from '@/types/api';

export const SESSION_STORAGE_KEY = 'todoslice_session_v1';

export interface StoredSession {
  accessToken: string;
  refreshToken: string;
  accessTokenExpiraEnUtc: string;
  refreshTokenExpiraEnUtc: string;
}

export function loadSession(): StoredSession | null {
  try {
    const raw = localStorage.getItem(SESSION_STORAGE_KEY);
    if (!raw) return null;
    const parsed = JSON.parse(raw) as Partial<StoredSession>;
    if (
      typeof parsed.accessToken === 'string' &&
      typeof parsed.refreshToken === 'string' &&
      typeof parsed.accessTokenExpiraEnUtc === 'string' &&
      typeof parsed.refreshTokenExpiraEnUtc === 'string'
    ) {
      return parsed as StoredSession;
    }
    return null;
  } catch {
    return null;
  }
}

export function saveSession(auth: AuthResponse): StoredSession {
  const session: StoredSession = {
    accessToken: auth.accessToken,
    refreshToken: auth.refreshToken,
    accessTokenExpiraEnUtc: auth.accessTokenExpiraEnUtc,
    refreshTokenExpiraEnUtc: auth.refreshTokenExpiraEnUtc,
  };
  localStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(session));
  return session;
}

export function clearSession(): void {
  localStorage.removeItem(SESSION_STORAGE_KEY);
}

export function isTimestampExpired(utcIso: string | null | undefined, bufferMs = 0): boolean {
  if (!utcIso) return true;
  const expiresAt = Date.parse(utcIso);
  if (Number.isNaN(expiresAt)) return true;
  return Date.now() + bufferMs >= expiresAt;
}

export function isAccessTokenExpiringSoon(session: StoredSession | null, bufferMs = 60_000): boolean {
  if (!session?.accessToken) return true;
  return isTimestampExpired(session.accessTokenExpiraEnUtc, bufferMs);
}

export function isRefreshTokenValid(session: StoredSession | null): boolean {
  if (!session?.refreshToken) return false;
  return !isTimestampExpired(session.refreshTokenExpiraEnUtc, 5_000);
}
