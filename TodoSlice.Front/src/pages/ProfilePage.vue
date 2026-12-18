<template>
  <q-page class="q-pa-md q-pa-lg-lg">
    <div class="row q-col-gutter-lg">
      <!-- Tarjeta principal de perfil -->
      <div class="col-12 col-md-7">
        <div class="ts-card q-pa-xl">
          <div class="row items-center q-gutter-md q-mb-lg">
            <UserAvatar :name="authStore.user?.nombre" :size="74" show-ring />
            <div>
              <div class="text-h5 ts-title">{{ authStore.user?.nombre }}</div>
              <div class="text-body2 ts-muted">{{ authStore.user?.email }}</div>
              <div class="row items-center q-gutter-xs q-mt-xs">
                <q-chip dense color="red-1" text-color="primary" class="text-weight-semibold">
                  {{ authStore.user?.rolNombre }}
                </q-chip>
                <q-chip
                  dense
                  :color="authStore.user?.activo ? 'green-1' : 'grey-3'"
                  :text-color="authStore.user?.activo ? 'positive' : 'grey-7'"
                >
                  {{ authStore.user?.activo ? 'Cuenta Activa' : 'Inactiva' }}
                </q-chip>
              </div>
            </div>
          </div>

          <q-separator class="q-my-md" />

          <div class="row q-col-gutter-md text-body2">
            <div class="col-12 col-sm-6">
              <div class="text-caption ts-muted">Identificador</div>
              <div class="text-weight-medium ellipsis">{{ authStore.user?.id }}</div>
            </div>
            <div class="col-12 col-sm-6">
              <div class="text-caption ts-muted">Fecha de registro</div>
              <div class="text-weight-medium">
                {{ formatDateTime(authStore.user?.fechaCreacionUtc) }}
              </div>
            </div>
            <div class="col-12 col-sm-6">
              <div class="text-caption ts-muted">Última actualización</div>
              <div class="text-weight-medium">
                {{ formatDateTime(authStore.user?.fechaActualizacionUtc) }}
              </div>
            </div>
            <div class="col-12 col-sm-6">
              <div class="text-caption ts-muted">Permisos asignados</div>
              <div class="text-weight-bold" style="color: var(--ts-red)">
                {{ authStore.permissions.length }} permisos activos
              </div>
            </div>
          </div>

          <q-separator class="q-my-lg" />

          <div class="text-subtitle2 ts-title q-mb-sm">Permisos de tu rol</div>
          <div class="row q-gutter-xs">
            <q-chip
              v-for="perm in authStore.permissions"
              :key="perm"
              dense
              outline
              color="primary"
              icon="verified_user"
              class="text-weight-medium"
            >
              {{ perm }}
            </q-chip>
            <div v-if="authStore.permissions.length === 0" class="text-caption ts-muted">
              No tienes permisos asignados actualmente.
            </div>
          </div>
        </div>
      </div>

      <!-- Tarjeta de seguridad y gestión de Refresh Token -->
      <div class="col-12 col-md-5">
        <div class="ts-card q-pa-xl full-height column justify-between">
          <div>
            <div class="row items-center q-gutter-sm q-mb-md">
              <q-avatar size="40px" color="red-1" text-color="primary">
                <q-icon name="security" size="22px" />
              </q-avatar>
              <div>
                <div class="text-subtitle1 ts-title">Seguridad de Sesión</div>
                <div class="text-caption ts-muted">Rotación automática y revocación JWT</div>
              </div>
            </div>

            <q-list separator class="q-my-md">
              <q-item class="q-px-none">
                <q-item-section>
                  <q-item-label caption>Access Token expira</q-item-label>
                  <q-item-label class="text-weight-medium">
                    {{ formatDateTime(authStore.session?.accessTokenExpiraEnUtc) }}
                  </q-item-label>
                </q-item-section>
                <q-item-section side>
                  <q-icon name="timer" color="secondary" />
                </q-item-section>
              </q-item>

              <q-item class="q-px-none">
                <q-item-section>
                  <q-item-label caption>Refresh Token expira</q-item-label>
                  <q-item-label class="text-weight-medium">
                    {{ formatDateTime(authStore.session?.refreshTokenExpiraEnUtc) }}
                  </q-item-label>
                </q-item-section>
                <q-item-section side>
                  <q-icon name="autorenew" color="positive" />
                </q-item-section>
              </q-item>
            </q-list>

            <q-banner rounded class="bg-grey-2 text-dark q-mb-lg" dense>
              <template #avatar>
                <q-icon name="info_outline" color="primary" />
              </template>
              <span class="text-caption">
                Tu sesión se renueva automáticamente antes de expirar sin pedirte contraseña de
                nuevo. Si un administrador cambia tu rol o permisos, tu token se revocará por
                seguridad.
              </span>
            </q-banner>
          </div>

          <div class="column q-gutter-sm">
            <q-btn
              color="secondary"
              unelevated
              no-caps
              icon="autorenew"
              label="Rotar y renovar token ahora"
              style="border-radius: 12px"
              :loading="refreshing"
              @click="handleRefreshToken"
            />
            <q-btn
              color="primary"
              outline
              no-caps
              icon="power_settings_new"
              label="Revocar token y cerrar sesión"
              style="border-radius: 12px"
              :loading="revoking"
              @click="handleRevokeAndLogout"
            />
          </div>
        </div>
      </div>
    </div>
  </q-page>
</template>

<script setup lang="ts">
import { onMounted, ref } from 'vue';
import { useQuasar } from 'quasar';
import { useAuthStore } from '@/stores/authStore';
import { formatDateTime } from '@/utils/formatters';
import { parseApiError } from '@/utils/errorHandler';
import UserAvatar from '@/components/UserAvatar.vue';

const $q = useQuasar();
const authStore = useAuthStore();

const refreshing = ref(false);
const revoking = ref(false);

async function handleRefreshToken(): Promise<void> {
  refreshing.value = true;
  try {
    await authStore.refreshNow();
    $q.notify({
      type: 'positive',
      message: 'Access Token y Refresh Token rotados correctamente.',
    });
  } catch (error) {
    $q.notify({
      type: 'negative',
      message: parseApiError(error, 'No se pudo renovar el token.').message,
    });
  } finally {
    refreshing.value = false;
  }
}

async function handleRevokeAndLogout(): Promise<void> {
  revoking.value = true;
  try {
    await authStore.logout(true);
    $q.notify({
      type: 'info',
      message: 'Refresh Token revocado en el servidor y sesión cerrada.',
    });
  } finally {
    revoking.value = false;
  }
}

onMounted(() => {
  void authStore.fetchProfile();
});
</script>
