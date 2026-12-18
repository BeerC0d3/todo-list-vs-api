<template>
  <q-dialog :model-value="modelValue" @update:model-value="$emit('update:modelValue', $event)">
    <q-card class="ts-card q-pa-sm" style="width: 490px; max-width: 94vw">
      <q-card-section class="row items-center justify-between q-pb-sm">
        <div class="text-h6 ts-title">
          {{ isEdit ? 'Editar Usuario' : 'Nuevo Usuario' }}
        </div>
        <q-btn flat round dense icon="close" color="grey-7" v-close-popup />
      </q-card-section>

      <q-card-section class="q-pt-xs">
        <q-banner v-if="errorMessage" rounded dense class="bg-red-1 text-primary q-mb-md">
          <template #avatar><q-icon name="error_outline" color="primary" /></template>
          {{ errorMessage }}
        </q-banner>

        <q-form class="q-gutter-md" @submit.prevent="onSubmit">
          <div>
            <div class="text-caption text-weight-medium q-mb-xs">Nombre completo *</div>
            <q-input
              v-model="form.nombre"
              outlined
              dense
              autofocus
              placeholder="Ej. Carlos Méndez"
              class="ts-form-input"
              maxlength="100"
              :rules="[
                (v) => !!v?.trim() || 'El nombre es obligatorio.',
                (v) => v.trim().length <= 100 || 'Máximo 100 caracteres.',
              ]"
            >
              <template #prepend>
                <q-icon name="person_outline" color="grey-6" />
              </template>
            </q-input>
          </div>

          <div>
            <div class="text-caption text-weight-medium q-mb-xs">Correo electrónico *</div>
            <q-input
              v-model="form.email"
              outlined
              dense
              type="email"
              placeholder="usuario@todoslice.dev"
              class="ts-form-input"
              maxlength="256"
              :rules="[
                (v) => !!v?.trim() || 'El correo electrónico es obligatorio.',
                (v) => /.+@.+\..+/.test(v) || 'El formato del correo no es válido.',
                (v) => v.trim().length <= 256 || 'Máximo 256 caracteres.',
              ]"
            >
              <template #prepend>
                <q-icon name="mail_outline" color="grey-6" />
              </template>
            </q-input>
          </div>

          <div v-if="!isEdit">
            <div class="text-caption text-weight-medium q-mb-xs">Contraseña *</div>
            <q-input
              v-model="form.password"
              outlined
              dense
              :type="showPassword ? 'text' : 'password'"
              placeholder="Mínimo 8 caracteres"
              class="ts-form-input"
              maxlength="100"
              :rules="[
                (v) => !!v || 'La contraseña es obligatoria.',
                (v) => v.length >= 8 || 'La contraseña debe tener al menos 8 caracteres.',
                (v) => v.length <= 100 || 'Máximo 100 caracteres.',
              ]"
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

          <div v-if="roleOptions.length > 0">
            <div class="text-caption text-weight-medium q-mb-xs">Rol *</div>
            <q-select
              v-model="form.rolId"
              :options="roleOptions"
              option-value="value"
              option-label="label"
              emit-value
              map-options
              outlined
              dense
              class="ts-form-input"
              :rules="[(v) => !!v || 'Selecciona un rol.']"
            >
              <template #prepend>
                <q-icon name="badge" color="grey-6" />
              </template>
            </q-select>
          </div>

          <q-banner
            v-if="isEdit && roleChanged"
            rounded
            dense
            class="bg-amber-1 text-dark"
          >
            <template #avatar><q-icon name="warning_amber" color="warning" /></template>
            <span class="text-caption">
              Al cambiar el rol, se revocarán los Refresh Tokens activos de este usuario.
            </span>
          </q-banner>

          <div v-if="!isEdit" class="row items-center justify-between q-px-xs">
            <div>
              <div class="text-caption text-weight-medium">Cuenta activa</div>
              <div class="text-caption ts-muted" style="font-size: 0.72rem">
                Permite al usuario iniciar sesión inmediatamente.
              </div>
            </div>
            <q-toggle v-model="form.activo" color="positive" />
          </div>

          <div class="row justify-end q-gutter-sm q-pt-sm">
            <q-btn flat no-caps label="Cancelar" color="grey-7" v-close-popup />
            <q-btn
              type="submit"
              color="primary"
              unelevated
              no-caps
              style="border-radius: 10px"
              :label="isEdit ? 'Guardar cambios' : 'Crear usuario'"
              :loading="saving"
            />
          </div>
        </q-form>
      </q-card-section>
    </q-card>
  </q-dialog>
</template>

<script setup lang="ts">
import { computed, reactive, ref, watch } from 'vue';
import { useQuasar } from 'quasar';
import { usuarioService } from '@/services/usuarioService';
import type { RolItem, UsuarioListItem } from '@/types/api';
import { parseApiError } from '@/utils/errorHandler';

interface Props {
  modelValue: boolean;
  user?: UsuarioListItem | null;
  roles: RolItem[];
}

const props = withDefaults(defineProps<Props>(), {
  user: null,
});

const emit = defineEmits<{
  (e: 'update:modelValue', value: boolean): void;
  (e: 'saved', userId?: string): void;
}>();

const $q = useQuasar();

const form = reactive({
  nombre: '',
  email: '',
  password: '',
  rolId: '',
  activo: true,
});

const showPassword = ref(false);
const saving = ref(false);
const errorMessage = ref('');

const isEdit = computed(() => Boolean(props.user?.id));
const roleOptions = computed(() =>
  props.roles.map((r) => ({
    label: r.nombre,
    value: r.id,
  })),
);

const roleChanged = computed(
  () => Boolean(props.user && form.rolId && form.rolId !== props.user.rolId),
);

function getDefaultRoleId(): string {
  const userRole = props.roles.find((r) => r.nombre.toLowerCase() === 'user');
  return userRole?.id || props.roles[0]?.id || '';
}

watch(
  () => [props.modelValue, props.user, props.roles],
  () => {
    if (props.modelValue) {
      errorMessage.value = '';
      showPassword.value = false;
      form.nombre = props.user?.nombre ?? '';
      form.email = props.user?.email ?? '';
      form.password = '';
      form.rolId = props.user?.rolId ?? getDefaultRoleId();
      form.activo = props.user?.activo ?? true;
    }
  },
  { immediate: true },
);

async function onSubmit(): Promise<void> {
  saving.value = true;
  errorMessage.value = '';
  try {
    if (props.user) {
      await usuarioService.update(props.user.id, {
        nombre: form.nombre.trim(),
        email: form.email.trim(),
      });

      if (roleChanged.value && form.rolId) {
        await usuarioService.assignRole(props.user.id, { rolId: form.rolId });
        $q.notify({
          type: 'positive',
          message: 'Usuario y rol actualizados (tokens activos del usuario revocados).',
        });
      } else {
        $q.notify({
          type: 'positive',
          message: 'Usuario actualizado correctamente.',
        });
      }

      emit('update:modelValue', false);
      emit('saved', props.user.id);
    } else {
      const created = await usuarioService.create({
        nombre: form.nombre.trim(),
        email: form.email.trim(),
        password: form.password,
        rolId: form.rolId,
        activo: form.activo,
      });

      $q.notify({
        type: 'positive',
        message: `Usuario "${created.nombre}" creado correctamente.`,
      });

      emit('update:modelValue', false);
      emit('saved', created.id);
    }
  } catch (error) {
    errorMessage.value = parseApiError(error, 'No se pudo guardar el usuario.').message;
  } finally {
    saving.value = false;
  }
}
</script>
