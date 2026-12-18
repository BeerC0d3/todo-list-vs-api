<template>
  <q-layout view="lHh Lpr lFf" class="ts-app-shell">
    <!-- Sidebar rojo vibrante estilo Sahara -->
    <q-drawer
      v-model="leftDrawerOpen"
      show-if-above
      :width="235"
      :breakpoint="1024"
      class="ts-sidebar"
    >
      <div class="column full-height justify-between no-wrap">
        <!-- Brand + Navegación -->
        <div>
          <div class="row items-center q-px-lg q-pt-xl q-pb-lg cursor-pointer" @click="goTo('dashboard')">
            <div class="brand-badge row items-center justify-center q-mr-sm">
              <q-icon name="check_circle" color="primary" size="22px" />
            </div>
            <span class="text-white text-weight-bold brand-name">TodoSlice</span>
          </div>

          <q-list class="q-mt-md">
            <q-item
              v-for="item in visibleNavItems"
              :key="item.name"
              clickable
              :to="{ name: item.name }"
              class="ts-nav-item"
              active-class="ts-nav-item--active"
            >
              <q-item-section avatar style="min-width: 34px">
                <q-icon :name="item.icon" size="20px" />
              </q-item-section>
              <q-item-section>
                <div class="row items-center justify-between no-wrap">
                  <span>{{ item.label }}</span>
                  <span
                    v-if="item.badgeCount && item.badgeCount > 0"
                    class="ts-sidebar-badge q-ml-xs"
                  >
                    {{ item.badgeCount }}
                  </span>
                </div>
              </q-item-section>
            </q-item>
          </q-list>
        </div>

        <!-- Botón Logout + Rol del usuario -->
        <div class="q-px-lg q-pb-lg column items-center">
          <q-btn
            unelevated
            no-caps
            class="ts-logout-btn full-width"
            icon="power_settings_new"
            label="Cerrar sesión"
            :loading="loggingOut"
            @click="handleLogout"
          />
          <div class="text-white text-caption q-mt-sm" style="opacity: 0.85; font-weight: 500">
            {{ authStore.user?.rolNombre || 'Usuario' }}
          </div>
        </div>
      </div>
    </q-drawer>

    <!-- Header limpio -->
    <q-header class="ts-header" height-hint="72">
      <q-toolbar class="q-px-lg" style="min-height: 72px">
        <q-btn
          flat
          dense
          round
          icon="menu"
          color="dark"
          class="lt-md q-mr-sm"
          @click="leftDrawerOpen = !leftDrawerOpen"
        />

        <div class="text-subtitle1 text-weight-medium ts-muted">
          {{ pageTitle }}
        </div>

        <q-space />

        <!-- Saludo + Avatar + Menú -->
        <div class="row items-center q-gutter-sm">
          <div class="gt-xs text-body2" style="color: var(--ts-red)">
            Bienvenido,
            <strong class="text-weight-bold">{{ firstName }}</strong>
          </div>

          <q-btn flat round dense class="q-ml-xs">
            <div class="row items-center no-wrap">
              <UserAvatar :name="authStore.user?.nombre" :size="38" />
              <q-icon name="arrow_drop_down" size="18px" color="grey-7" />
            </div>

            <q-menu anchor="bottom right" self="top right" class="ts-card" style="min-width: 220px">
              <div class="q-pa-md">
                <div class="text-weight-bold text-body2">{{ authStore.user?.nombre }}</div>
                <div class="text-caption ts-muted">{{ authStore.user?.email }}</div>
                <q-chip
                  dense
                  size="sm"
                  color="red-1"
                  text-color="primary"
                  class="q-mt-xs text-weight-medium"
                >
                  {{ authStore.user?.rolNombre }}
                </q-chip>
              </div>
              <q-separator />
              <q-list dense>
                <q-item clickable v-close-popup :to="{ name: 'profile' }">
                  <q-item-section avatar><q-icon name="person_outline" size="18px" /></q-item-section>
                  <q-item-section>Mi Perfil</q-item-section>
                </q-item>
                <q-item clickable v-close-popup @click="handleManualRefresh">
                  <q-item-section avatar><q-icon name="autorenew" size="18px" /></q-item-section>
                  <q-item-section>Renovar sesión</q-item-section>
                </q-item>
                <q-separator />
                <q-item clickable v-close-popup @click="handleLogout">
                  <q-item-section avatar>
                    <q-icon name="power_settings_new" color="primary" size="18px" />
                  </q-item-section>
                  <q-item-section class="text-primary text-weight-medium">
                    Cerrar sesión
                  </q-item-section>
                </q-item>
              </q-list>
            </q-menu>
          </q-btn>

          <q-btn flat round dense icon="notifications" color="grey-8" @click="goTo('todos')">
            <q-badge
              v-if="authStore.pendingTodosCount > 0"
              color="primary"
              floating
              rounded
            >
              {{ authStore.pendingTodosCount }}
            </q-badge>
            <q-tooltip>Tareas pendientes</q-tooltip>
          </q-btn>
        </div>
      </q-toolbar>
    </q-header>

    <!-- Contenido principal -->
    <q-page-container class="ts-page-container">
      <router-view />
    </q-page-container>
  </q-layout>
</template>

<script setup lang="ts">
import { computed, ref } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { useQuasar } from 'quasar';
import { useAuthStore } from '@/stores/authStore';
import { PERMISSIONS } from '@/types/api';
import { parseApiError } from '@/utils/errorHandler';
import UserAvatar from '@/components/UserAvatar.vue';

interface NavItem {
  name: string;
  label: string;
  icon: string;
  permission?: string;
  badgeCount?: number;
}

const route = useRoute();
const router = useRouter();
const $q = useQuasar();
const authStore = useAuthStore();

const leftDrawerOpen = ref(false);
const loggingOut = ref(false);

const pageTitle = computed(() => (route.meta.title as string) || 'Dashboard');

const firstName = computed(() => {
  const full = authStore.user?.nombre || 'Usuario';
  return full.trim().split(/\s+/)[0];
});

const visibleNavItems = computed<NavItem[]>(() => {
  const items: NavItem[] = [
    {
      name: 'dashboard',
      label: 'Dashboard',
      icon: 'grid_view',
    },
    {
      name: 'profile',
      label: 'Perfil',
      icon: 'person',
    },
    {
      name: 'todos',
      label: 'Mis Tareas',
      icon: 'task_alt',
      permission: PERMISSIONS.TODOS.READ,
      badgeCount: authStore.pendingTodosCount,
    },
    {
      name: 'admin-todos',
      label: 'Todas las Tareas',
      icon: 'fact_check',
      permission: PERMISSIONS.TODOS.READ_ALL,
    },
    {
      name: 'admin-users',
      label: 'Usuarios',
      icon: 'group',
      permission: PERMISSIONS.USERS.READ,
    },
    {
      name: 'admin-roles',
      label: 'Roles y Permisos',
      icon: 'admin_panel_settings',
      permission: PERMISSIONS.ROLES.MANAGE,
    },
  ];

  return items.filter((item) => !item.permission || authStore.hasPermission(item.permission));
});

function goTo(name: string): void {
  void router.push({ name });
}

async function handleManualRefresh(): Promise<void> {
  try {
    await authStore.refreshNow();
    $q.notify({
      type: 'positive',
      message: 'Token renovado y permisos actualizados correctamente.',
    });
  } catch (error) {
    $q.notify({
      type: 'negative',
      message: parseApiError(error, 'No se pudo renovar la sesión.').message,
    });
  }
}

async function handleLogout(): Promise<void> {
  loggingOut.value = true;
  try {
    await authStore.logout(true);
    $q.notify({
      type: 'info',
      message: 'Sesión cerrada y token revocado en el servidor.',
    });
  } finally {
    loggingOut.value = false;
  }
}
</script>

<style scoped lang="scss">
.ts-app-shell {
  background: var(--ts-canvas);
}

.ts-header {
  background: var(--ts-canvas) !important;
  color: var(--ts-text);
  border-bottom: 1px solid rgba(237, 241, 247, 0.7);
}

.brand-badge {
  width: 36px;
  height: 36px;
  background: #ffffff;
  border-radius: 10px;
  box-shadow: 0 4px 12px rgba(0, 0, 0, 0.14);
}

.brand-name {
  font-size: 1.32rem;
  letter-spacing: -0.02em;
}

.ts-page-container {
  background: var(--ts-canvas);
}
</style>
