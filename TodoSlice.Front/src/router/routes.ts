import type { RouteRecordRaw } from 'vue-router';
import { PERMISSIONS } from '@/types/api';

declare module 'vue-router' {
  interface RouteMeta {
    requiresAuth?: boolean;
    guestOnly?: boolean;
    permission?: string;
    title?: string;
  }
}

export const routes: RouteRecordRaw[] = [
  {
    path: '/login',
    name: 'login',
    component: () => import('@/pages/auth/LoginPage.vue'),
    meta: { guestOnly: true, title: 'Iniciar Sesión' },
  },
  {
    path: '/register',
    name: 'register',
    component: () => import('@/pages/auth/RegisterPage.vue'),
    meta: { guestOnly: true, title: 'Crear Cuenta' },
  },
  {
    path: '/',
    component: () => import('@/layouts/MainLayout.vue'),
    meta: { requiresAuth: true },
    redirect: { name: 'dashboard' },
    children: [
      {
        path: 'dashboard',
        name: 'dashboard',
        component: () => import('@/pages/DashboardPage.vue'),
        meta: { requiresAuth: true, title: 'Dashboard' },
      },
      {
        path: 'perfil',
        name: 'profile',
        component: () => import('@/pages/ProfilePage.vue'),
        meta: { requiresAuth: true, title: 'Perfil' },
      },
      {
        path: 'todos',
        name: 'todos',
        component: () => import('@/pages/todos/TodosPage.vue'),
        meta: {
          requiresAuth: true,
          permission: PERMISSIONS.TODOS.READ,
          title: 'Mis Tareas',
        },
      },
      {
        path: 'admin/todos',
        name: 'admin-todos',
        component: () => import('@/pages/todos/AdminTodosPage.vue'),
        meta: {
          requiresAuth: true,
          permission: PERMISSIONS.TODOS.READ_ALL,
          title: 'Todas las Tareas',
        },
      },
      {
        path: 'admin/usuarios',
        name: 'admin-users',
        component: () => import('@/pages/admin/UsersPage.vue'),
        meta: {
          requiresAuth: true,
          permission: PERMISSIONS.USERS.READ,
          title: 'Usuarios',
        },
      },
      {
        path: 'admin/roles',
        name: 'admin-roles',
        component: () => import('@/pages/admin/RolesPage.vue'),
        meta: {
          requiresAuth: true,
          permission: PERMISSIONS.ROLES.MANAGE,
          title: 'Roles y Permisos',
        },
      },
      {
        path: 'acceso-denegado',
        name: 'forbidden',
        component: () => import('@/pages/ForbiddenPage.vue'),
        meta: { requiresAuth: true, title: 'Acceso Denegado' },
      },
    ],
  },
  {
    path: '/:catchAll(.*)*',
    redirect: { name: 'dashboard' },
  },
];
