<template>
  <div class="auth-page row full-height">
    <!-- Panel izquierdo rojo Sahara -->
    <div class="col-12 col-md-5 auth-hero column justify-between q-pa-xl text-white gt-sm">
      <div class="row items-center">
        <div class="brand-badge row items-center justify-center q-mr-sm">
          <q-icon name="check_circle" color="primary" size="24px" />
        </div>
        <span class="text-h5 text-weight-bold">TodoSlice</span>
      </div>

      <div class="q-my-auto">
        <div class="text-h3 text-weight-bold q-mb-md" style="line-height: 1.15">
          Organiza tus tareas con seguridad granular.
        </div>
        <p class="text-body1" style="opacity: 0.88; max-width: 420px">
          Autenticación JWT con rotación automática de Refresh Tokens, revocación inmediata y
          control de permisos basado en roles.
        </p>

        <div class="row q-gutter-sm q-mt-lg">
          <q-chip color="white" text-color="primary" icon="verified_user" class="text-weight-medium">
            Refresh Token Rotation
          </q-chip>
          <q-chip color="white" text-color="primary" icon="shield" class="text-weight-medium">
            Rutas Protegidas
          </q-chip>
        </div>
      </div>

      <div class="text-caption" style="opacity: 0.75">
        TodoSlice · Quasar / Vue 3 + .NET 9 Vertical Slice API
      </div>
    </div>

    <!-- Panel derecho formulario -->
    <div class="col-12 col-md-7 column items-center justify-center q-pa-lg">
      <div class="ts-card q-pa-xl auth-card full-width">
        <div class="lt-md row items-center justify-center q-mb-lg">
          <div class="brand-badge-red row items-center justify-center q-mr-sm">
            <q-icon name="check_circle" color="white" size="22px" />
          </div>
          <span class="text-h5 text-weight-bold" style="color: var(--ts-red)">TodoSlice</span>
        </div>

        <div class="text-h5 ts-title q-mb-xs">Iniciar Sesión</div>
        <div class="text-body2 ts-muted q-mb-lg">
          Ingresa tus credenciales para acceder a tu panel de trabajo.
        </div>

        <q-banner
          v-if="errorMessage"
          rounded
          class="bg-red-1 text-primary q-mb-md"
          dense
        >
          <template #avatar>
            <q-icon name="error_outline" color="primary" />
          </template>
          {{ errorMessage }}
        </q-banner>

        <q-form class="q-gutter-md" @submit.prevent="onSubmit">
          <div>
            <div class="text-caption text-weight-medium q-mb-xs">Correo electrónico</div>
            <q-input
              v-model="form.email"
              outlined
              dense
              type="email"
              placeholder="admin@todoslice.dev"
              class="ts-form-input"
              :rules="[
                (v) => !!v?.trim() || 'El correo electrónico es obligatorio.',
                (v) => /.+@.+\..+/.test(v) || 'El formato del correo no es válido.',
              ]"
            >
              <template #prepend>
                <q-icon name="mail_outline" color="grey-6" />
              </template>
            </q-input>
          </div>

          <div>
            <div class="text-caption text-weight-medium q-mb-xs">Contraseña</div>
            <q-input
              v-model="form.password"
              outlined
              dense
              :type="showPassword ? 'text' : 'password'"
              placeholder="••••••••"
              class="ts-form-input"
              :rules="[(v) => !!v || 'La contraseña es obligatoria.']"
            >
              <template #prepend>
                <q-icon name="lock_outline" color="grey-6" />
              </template>
              <template #append>
                <q-icon
                  :name="showPassword ? 'visibility_off' : 'visibility'"
                  class="cursor-pointer"
                  color="grey-6"
                  @click="showPassword = !showPassword"
                />
              </template>
            </q-input>
          </div>

          <q-btn
            type="submit"
            color="primary"
            unelevated
            no-caps
            size="md"
            class="full-width q-py-sm text-weight-semibold"
            style="border-radius: 12px"
            label="Ingresar"
            :loading="submitting"
          />
        </q-form>

        <div class="text-center q-mt-lg text-body2 ts-muted">
          ¿Aún no tienes una cuenta?
          <router-link :to="{ name: 'register' }" class="ts-see-more q-ml-xs">
            Regístrate aquí
          </router-link>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { reactive, ref } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { useQuasar } from 'quasar';
import { useAuthStore } from '@/stores/authStore';
import { parseApiError } from '@/utils/errorHandler';

const route = useRoute();
const router = useRouter();
const $q = useQuasar();
const authStore = useAuthStore();

const form = reactive({
  email: '',
  password: '',
});

const showPassword = ref(false);
const submitting = ref(false);
const errorMessage = ref('');

async function onSubmit(): Promise<void> {
  errorMessage.value = '';
  submitting.value = true;
  try {
    await authStore.login({
      email: form.email.trim(),
      password: form.password,
    });
    $q.notify({
      type: 'positive',
      message: `¡Bienvenido de nuevo, ${authStore.user?.nombre || ''}!`,
    });
    const redirect = typeof route.query.redirect === 'string' ? route.query.redirect : '/dashboard';
    await router.replace(redirect);
  } catch (error) {
    errorMessage.value = parseApiError(error, 'No se pudo iniciar sesión.').message;
  } finally {
    submitting.value = false;
  }
}
</script>

<style scoped lang="scss">
.auth-page {
  min-height: 100vh;
  background: var(--ts-canvas);
}

.auth-hero {
  background: linear-gradient(155deg, #e30613 0%, #b8040f 100%);
}

.auth-card {
  max-width: 440px;
}

.brand-badge {
  width: 40px;
  height: 40px;
  background: #ffffff;
  border-radius: 12px;
}

.brand-badge-red {
  width: 38px;
  height: 38px;
  background: var(--ts-red);
  border-radius: 12px;
}
</style>
