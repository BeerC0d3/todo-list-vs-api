import { createRouter, createWebHistory } from 'vue-router';
import { routes } from './routes';
import { registerAuthRouterRedirect, useAuthStore } from '@/stores/authStore';

export const router = createRouter({
  history: createWebHistory(),
  routes,
  scrollBehavior: () => ({ left: 0, top: 0 }),
});

registerAuthRouterRedirect((path) => {
  if (router.currentRoute.value.path !== path) {
    void router.replace(path);
  }
});

router.beforeEach(async (to) => {
  const authStore = useAuthStore();

  // Asegurar restauración de sesión / rotación silenciosa antes de evaluar guardias
  if (!authStore.initialized) {
    await authStore.initialize();
  }

  const requiresAuth = to.matched.some((record) => record.meta.requiresAuth);
  const guestOnly = to.matched.some((record) => record.meta.guestOnly);

  if (requiresAuth && !authStore.isAuthenticated) {
    return {
      name: 'login',
      query: to.fullPath && to.fullPath !== '/dashboard' ? { redirect: to.fullPath } : undefined,
    };
  }

  if (guestOnly && authStore.isAuthenticated) {
    return { name: 'dashboard' };
  }

  const requiredPermission = to.meta.permission;
  if (requiredPermission && !authStore.hasPermission(requiredPermission)) {
    return { name: 'forbidden' };
  }

  return true;
});

router.afterEach((to) => {
  const title = to.meta.title ? `${to.meta.title} — TodoSlice` : 'TodoSlice';
  document.title = title;
});
