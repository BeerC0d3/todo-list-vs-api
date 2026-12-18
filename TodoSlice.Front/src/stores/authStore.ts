import { computed, ref } from 'vue';
import { defineStore } from 'pinia';
import { Notify } from 'quasar';
import { authService } from '@/services/authService';
import { usuarioService } from '@/services/usuarioService';
import { todoService } from '@/services/todoService';
import { refreshSessionOnce, registerHttpAuthCallbacks } from '@/services/http';
import {
  clearSession,
  isAccessTokenExpiringSoon,
  isRefreshTokenValid,
  loadSession,
  saveSession,
  SESSION_STORAGE_KEY,
  type StoredSession,
} from '@/services/tokenStorage';
import { PERMISSIONS, type LoginRequest, type RegisterRequest, type UserProfile } from '@/types/api';

let proactiveTimerId: ReturnType<typeof setTimeout> | null = null;
let initPromise: Promise<void> | null = null;
let routerRedirectHandler: ((path: string) => void) | null = null;
let storageListenerBound = false;

export function registerAuthRouterRedirect(handler: (path: string) => void): void {
  routerRedirectHandler = handler;
}

export const useAuthStore = defineStore('auth', () => {
  const user = ref<UserProfile | null>(null);
  const session = ref<StoredSession | null>(loadSession());
  const initialized = ref(false);
  const loadingProfile = ref(false);
  const pendingTodosCount = ref(0);

  const isAuthenticated = computed(() => Boolean(session.value?.accessToken && user.value));
  const permissions = computed(() => user.value?.permisos ?? []);

  function hasPermission(code: string): boolean {
    return permissions.value.includes(code);
  }

  function hasAnyPermission(codes: string[]): boolean {
    return codes.some((code) => permissions.value.includes(code));
  }

  function clearProactiveTimer(): void {
    if (proactiveTimerId !== null) {
      clearTimeout(proactiveTimerId);
      proactiveTimerId = null;
    }
  }

  function applySession(nextSession: StoredSession): void {
    session.value = nextSession;
    scheduleProactiveRefresh();
  }

  function clearLocalAuth(): void {
    clearProactiveTimer();
    clearSession();
    session.value = null;
    user.value = null;
    pendingTodosCount.value = 0;
  }

  function handleSessionExpired(reason?: string): void {
    const wasLoggedIn = Boolean(session.value || user.value);
    clearLocalAuth();
    if (wasLoggedIn && reason) {
      Notify.create({
        type: 'warning',
        message: reason,
        position: 'top-right',
        timeout: 4500,
      });
    }
    routerRedirectHandler?.('/login');
  }

  function scheduleProactiveRefresh(): void {
    clearProactiveTimer();
    const current = session.value;
    if (!current || !isRefreshTokenValid(current)) return;

    const accessExpMs = Date.parse(current.accessTokenExpiraEnUtc);
    if (Number.isNaN(accessExpMs)) return;

    // Renovar 60 segundos antes de expirar el access token (mínimo 5s)
    const refreshInMs = Math.max(5_000, accessExpMs - Date.now() - 60_000);

    proactiveTimerId = setTimeout(async () => {
      try {
        await refreshSessionOnce();
        await fetchProfile();
      } catch {
        // El callback onExpired del cliente HTTP ya gestiona la limpieza y redirección
      }
    }, refreshInMs);
  }

  function bindCrossTabSync(): void {
    if (storageListenerBound || typeof window === 'undefined') return;
    storageListenerBound = true;
    window.addEventListener('storage', (event: StorageEvent) => {
      if (event.key !== SESSION_STORAGE_KEY) return;
      if (!event.newValue) {
        clearLocalAuth();
        routerRedirectHandler?.('/login');
      } else {
        const synced = loadSession();
        if (synced) {
          applySession(synced);
        }
      }
    });
  }

  // Vincular callbacks HTTP <-> Pinia store
  registerHttpAuthCallbacks({
    onUpdated: (updated) => {
      applySession(updated);
    },
    onExpired: (reason) => {
      handleSessionExpired(reason);
    },
  });

  bindCrossTabSync();

  async function fetchProfile(): Promise<UserProfile> {
    loadingProfile.value = true;
    try {
      const profile = await usuarioService.getMe();
      user.value = profile;
      if (profile.permisos.includes(PERMISSIONS.TODOS.READ)) {
        void refreshPendingTodosCount();
      }
      return profile;
    } finally {
      loadingProfile.value = false;
    }
  }

  async function refreshPendingTodosCount(): Promise<void> {
    if (!hasPermission(PERMISSIONS.TODOS.READ)) {
      pendingTodosCount.value = 0;
      return;
    }
    try {
      const data = await todoService.listMine({ completada: false, page: 1, pageSize: 1 });
      pendingTodosCount.value = data.totalCount;
    } catch {
      // No interrumpir flujo principal si falla el contador
    }
  }

  /**
   * Restaura la sesión al arrancar la app:
   * - Si hay refreshToken válido y el accessToken expiró, rota tokens silenciosamente
   *   para que el usuario no tenga que ingresar credenciales nuevamente.
   * - Si el refreshToken expiró o fue revocado, limpia la sesión de forma segura.
   */
  async function initialize(): Promise<void> {
    if (initialized.value) return;
    if (initPromise) return initPromise;

    initPromise = (async () => {
      const stored = loadSession();
      if (!stored || !isRefreshTokenValid(stored)) {
        clearLocalAuth();
        initialized.value = true;
        return;
      }

      session.value = stored;

      try {
        if (isAccessTokenExpiringSoon(stored, 30_000)) {
          const refreshed = await refreshSessionOnce();
          applySession(refreshed);
        } else {
          scheduleProactiveRefresh();
        }
        await fetchProfile();
      } catch {
        clearLocalAuth();
      } finally {
        initialized.value = true;
        initPromise = null;
      }
    })();

    return initPromise;
  }

  async function login(payload: LoginRequest): Promise<void> {
    const auth = await authService.login(payload);
    const saved = saveSession(auth);
    applySession(saved);
    await fetchProfile();
    initialized.value = true;
  }

  async function register(payload: RegisterRequest): Promise<void> {
    const auth = await authService.register(payload);
    const saved = saveSession(auth);
    applySession(saved);
    await fetchProfile();
    initialized.value = true;
  }

  async function refreshNow(): Promise<void> {
    const refreshed = await refreshSessionOnce();
    applySession(refreshed);
    await fetchProfile();
  }

  async function logout(revokeOnServer = true): Promise<void> {
    const currentRefresh = session.value?.refreshToken;
    clearProactiveTimer();

    if (revokeOnServer && currentRefresh) {
      try {
        await authService.revoke(currentRefresh);
      } catch {
        // Incluso si el token ya estaba revocado o expirado, cerramos la sesión local
      }
    }

    clearLocalAuth();
    routerRedirectHandler?.('/login');
  }

  return {
    user,
    session,
    initialized,
    loadingProfile,
    pendingTodosCount,
    isAuthenticated,
    permissions,
    hasPermission,
    hasAnyPermission,
    initialize,
    fetchProfile,
    refreshPendingTodosCount,
    login,
    register,
    refreshNow,
    logout,
  };
});
