<template>
  <q-page class="q-pa-md q-pa-lg-lg">
    <div class="row items-center justify-between q-col-gutter-md q-mb-lg">
      <div>
        <div class="text-h5 ts-title">Gestión de Usuarios</div>
        <div class="text-caption ts-muted">
          Consulta, edita datos, asigna roles o activa/desactiva cuentas de usuario.
        </div>
      </div>
      <span class="ts-count-pill">{{ totalCount }} usuarios</span>
    </div>

    <!-- Filtros -->
    <div class="ts-card q-pa-md q-mb-lg">
      <div class="row items-center q-col-gutter-md">
        <div class="col-12 col-md-4">
          <q-input
            v-model="search"
            dense
            borderless
            placeholder="Buscar por nombre o correo..."
            class="ts-search-input"
            debounce="350"
            clearable
            @update:model-value="onFilterChange"
          >
            <template #prepend>
              <q-icon name="search" color="grey-6" size="18px" />
            </template>
          </q-input>
        </div>

        <div v-if="roles.length > 0" class="col-12 col-md-4">
          <q-select
            v-model="selectedRolId"
            :options="roleOptions"
            option-value="value"
            option-label="label"
            emit-value
            map-options
            outlined
            dense
            clearable
            label="Filtrar por rol"
            class="ts-form-input"
            @update:model-value="onFilterChange"
          />
        </div>

        <div class="col-12 col-md-4">
          <q-btn-toggle
            v-model="statusFilter"
            unelevated
            no-caps
            spread
            toggle-color="primary"
            color="grey-2"
            text-color="dark"
            style="border-radius: 12px"
            :options="[
              { label: 'Todos', value: 'all' },
              { label: 'Activos', value: 'active' },
              { label: 'Inactivos', value: 'inactive' },
            ]"
            @update:model-value="onFilterChange"
          />
        </div>
      </div>
    </div>

    <!-- Tabla de usuarios -->
    <q-table
      flat
      :rows="usuarios"
      :columns="columns"
      row-key="id"
      :loading="loading"
      hide-pagination
      :rows-per-page-options="[0]"
      class="ts-table"
      no-data-label="No se encontraron usuarios."
    >
      <template #body-cell-usuario="props">
        <q-td :props="props">
          <div class="row items-center no-wrap q-gutter-sm">
            <UserAvatar :name="props.row.nombre" :size="36" />
            <div>
              <div class="text-weight-semibold">
                {{ props.row.nombre }}
                <q-badge
                  v-if="props.row.id === authStore.user?.id"
                  color="secondary"
                  class="q-ml-xs"
                >
                  Tú
                </q-badge>
              </div>
              <div class="text-caption ts-muted">{{ props.row.email }}</div>
            </div>
          </div>
        </q-td>
      </template>

      <template #body-cell-rolNombre="props">
        <q-td :props="props">
          <q-chip dense color="red-1" text-color="primary" class="text-weight-medium">
            {{ props.row.rolNombre }}
          </q-chip>
        </q-td>
      </template>

      <template #body-cell-activo="props">
        <q-td :props="props">
          <q-chip
            dense
            :color="props.row.activo ? 'green-1' : 'grey-3'"
            :text-color="props.row.activo ? 'positive' : 'grey-7'"
            :icon="props.row.activo ? 'check_circle' : 'block'"
            class="text-weight-medium"
          >
            {{ props.row.activo ? 'Activo' : 'Inactivo' }}
          </q-chip>
        </q-td>
      </template>

      <template #body-cell-fechaCreacionUtc="props">
        <q-td :props="props" class="ts-muted">
          {{ formatDateTime(props.row.fechaCreacionUtc) }}
        </q-td>
      </template>

      <template #body-cell-acciones="props">
        <q-td :props="props" class="text-right">
          <div class="row items-center justify-end q-gutter-xs no-wrap">
            <q-btn
              flat
              round
              dense
              size="sm"
              icon="visibility"
              color="grey-7"
              @click="openDetail(props.row.id)"
            >
              <q-tooltip>Ver detalle y permisos</q-tooltip>
            </q-btn>

            <q-btn
              v-if="canManage"
              flat
              round
              dense
              size="sm"
              icon="edit"
              color="secondary"
              @click="openEdit(props.row)"
            >
              <q-tooltip>Editar nombre y correo</q-tooltip>
            </q-btn>

            <q-btn
              v-if="canManage && roles.length > 0"
              flat
              round
              dense
              size="sm"
              icon="badge"
              color="accent"
              @click="openAssignRole(props.row)"
            >
              <q-tooltip>Cambiar rol</q-tooltip>
            </q-btn>

            <q-btn
              v-if="canManage"
              unelevated
              size="xs"
              :color="props.row.activo ? 'primary' : 'positive'"
              :icon="props.row.activo ? 'block' : 'check'"
              class="ts-action-sq"
              :disable="props.row.id === authStore.user?.id && props.row.activo"
              @click="confirmToggleStatus(props.row)"
            >
              <q-tooltip>
                {{
                  props.row.id === authStore.user?.id && props.row.activo
                    ? 'No puedes desactivar tu propia cuenta'
                    : props.row.activo
                      ? 'Desactivar cuenta'
                      : 'Activar cuenta'
                }}
              </q-tooltip>
            </q-btn>
          </div>
        </q-td>
      </template>
    </q-table>

    <div v-if="totalPages > 1" class="row justify-center q-mt-lg">
      <q-pagination
        v-model="page"
        :max="totalPages"
        direction-links
        boundary-links
        color="primary"
        active-design="unelevated"
        active-color="primary"
        @update:model-value="loadUsuarios"
      />
    </div>

    <!-- Modal Detalle Usuario (GET /api/admin/usuarios/{id}) -->
    <q-dialog v-model="detailDialogOpen">
      <q-card class="ts-card q-pa-sm" style="width: 500px; max-width: 94vw">
        <q-card-section class="row items-center justify-between q-pb-sm">
          <div class="text-h6 ts-title">Detalle de Usuario</div>
          <q-btn flat round dense icon="close" color="grey-7" v-close-popup />
        </q-card-section>

        <q-card-section v-if="loadingDetail" class="q-py-lg flex flex-center">
          <q-spinner color="primary" size="36px" />
        </q-card-section>

        <q-card-section v-else-if="detailUser">
          <div class="row items-center q-gutter-md q-mb-md">
            <UserAvatar :name="detailUser.nombre" :size="54" show-ring />
            <div>
              <div class="text-subtitle1 text-weight-bold ts-title">{{ detailUser.nombre }}</div>
              <div class="text-caption ts-muted">{{ detailUser.email }}</div>
            </div>
          </div>

          <div class="row q-col-gutter-sm q-mb-md text-caption">
            <div class="col-6">
              <div class="ts-muted">Rol</div>
              <div class="text-weight-semibold">{{ detailUser.rolNombre }}</div>
            </div>
            <div class="col-6">
              <div class="ts-muted">Estado</div>
              <div class="text-weight-semibold">
                {{ detailUser.activo ? 'Activo' : 'Inactivo' }}
              </div>
            </div>
            <div class="col-6">
              <div class="ts-muted">Creado</div>
              <div>{{ formatDateTime(detailUser.fechaCreacionUtc) }}</div>
            </div>
            <div class="col-6">
              <div class="ts-muted">Actualizado</div>
              <div>{{ formatDateTime(detailUser.fechaActualizacionUtc) }}</div>
            </div>
          </div>

          <q-separator class="q-my-sm" />
          <div class="text-caption text-weight-bold ts-title q-mb-xs">Permisos efectivos</div>
          <div class="row q-gutter-xs">
            <q-chip
              v-for="p in detailUser.permisos"
              :key="p"
              dense
              size="sm"
              outline
              color="primary"
            >
              {{ p }}
            </q-chip>
          </div>
        </q-card-section>
      </q-card>
    </q-dialog>

    <!-- Modal Editar Usuario (PUT /api/admin/usuarios/{id}) -->
    <q-dialog v-model="editDialogOpen">
      <q-card class="ts-card q-pa-sm" style="width: 460px; max-width: 94vw">
        <q-card-section class="row items-center justify-between q-pb-sm">
          <div class="text-h6 ts-title">Editar Usuario</div>
          <q-btn flat round dense icon="close" color="grey-7" v-close-popup />
        </q-card-section>

        <q-card-section>
          <q-banner v-if="modalError" rounded dense class="bg-red-1 text-primary q-mb-md">
            <template #avatar><q-icon name="error_outline" color="primary" /></template>
            {{ modalError }}
          </q-banner>

          <q-form class="q-gutter-md" @submit.prevent="submitEdit">
            <div>
              <div class="text-caption text-weight-medium q-mb-xs">Nombre *</div>
              <q-input
                v-model="editForm.nombre"
                outlined
                dense
                class="ts-form-input"
                :rules="[
                  (v) => !!v?.trim() || 'El nombre es obligatorio.',
                  (v) => v.trim().length <= 100 || 'Máximo 100 caracteres.',
                ]"
              />
            </div>

            <div>
              <div class="text-caption text-weight-medium q-mb-xs">Correo electrónico *</div>
              <q-input
                v-model="editForm.email"
                outlined
                dense
                type="email"
                class="ts-form-input"
                :rules="[
                  (v) => !!v?.trim() || 'El correo electrónico es obligatorio.',
                  (v) => /.+@.+\..+/.test(v) || 'Correo electrónico no válido.',
                ]"
              />
            </div>

            <div class="row justify-end q-gutter-sm q-pt-sm">
              <q-btn flat no-caps label="Cancelar" color="grey-7" v-close-popup />
              <q-btn
                type="submit"
                color="primary"
                unelevated
                no-caps
                style="border-radius: 10px"
                label="Guardar cambios"
                :loading="saving"
              />
            </div>
          </q-form>
        </q-card-section>
      </q-card>
    </q-dialog>

    <!-- Modal Asignar Rol (PATCH /api/admin/usuarios/{id}/rol) -->
    <q-dialog v-model="roleDialogOpen">
      <q-card class="ts-card q-pa-sm" style="width: 440px; max-width: 94vw">
        <q-card-section class="row items-center justify-between q-pb-sm">
          <div class="text-h6 ts-title">Asignar Rol</div>
          <q-btn flat round dense icon="close" color="grey-7" v-close-popup />
        </q-card-section>

        <q-card-section>
          <div class="text-body2 q-mb-md">
            Usuario: <strong>{{ targetUser?.nombre }}</strong>
          </div>

          <q-select
            v-model="assignedRolId"
            :options="roleOptions"
            option-value="value"
            option-label="label"
            emit-value
            map-options
            outlined
            dense
            label="Selecciona un rol"
            class="ts-form-input q-mb-md"
          />

          <q-banner rounded dense class="bg-amber-1 text-dark q-mb-md">
            <template #avatar><q-icon name="warning_amber" color="warning" /></template>
            <span class="text-caption">
              Al cambiar el rol, todos los Refresh Tokens activos de este usuario serán revocados
              automáticamente.
            </span>
          </q-banner>

          <div class="row justify-end q-gutter-sm">
            <q-btn flat no-caps label="Cancelar" color="grey-7" v-close-popup />
            <q-btn
              color="primary"
              unelevated
              no-caps
              style="border-radius: 10px"
              label="Actualizar rol"
              :disable="!assignedRolId"
              :loading="saving"
              @click="submitAssignRole"
            />
          </div>
        </q-card-section>
      </q-card>
    </q-dialog>
  </q-page>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue';
import { useQuasar, type QTableColumn } from 'quasar';
import { useAuthStore } from '@/stores/authStore';
import { usuarioService } from '@/services/usuarioService';
import { rolService } from '@/services/rolService';
import {
  PERMISSIONS,
  type RolItem,
  type UsuarioDetail,
  type UsuarioListItem,
} from '@/types/api';
import { formatDateTime } from '@/utils/formatters';
import { parseApiError } from '@/utils/errorHandler';
import UserAvatar from '@/components/UserAvatar.vue';

const $q = useQuasar();
const authStore = useAuthStore();

const usuarios = ref<UsuarioListItem[]>([]);
const roles = ref<RolItem[]>([]);
const loading = ref(false);
const saving = ref(false);
const modalError = ref('');

const search = ref('');
const selectedRolId = ref<string | null>(null);
const statusFilter = ref<'all' | 'active' | 'inactive'>('all');
const page = ref(1);
const pageSize = 10;
const totalCount = ref(0);
const totalPages = ref(0);

const detailDialogOpen = ref(false);
const loadingDetail = ref(false);
const detailUser = ref<UsuarioDetail | null>(null);

const editDialogOpen = ref(false);
const targetUser = ref<UsuarioListItem | null>(null);
const editForm = reactive({ nombre: '', email: '' });

const roleDialogOpen = ref(false);
const assignedRolId = ref<string | null>(null);

const canManage = computed(() => authStore.hasPermission(PERMISSIONS.USERS.MANAGE));
const canManageRoles = computed(() => authStore.hasPermission(PERMISSIONS.ROLES.MANAGE));

const roleOptions = computed(() =>
  roles.value.map((r) => ({
    label: r.nombre,
    value: r.id,
  })),
);

const columns: QTableColumn[] = [
  { name: 'usuario', label: 'Usuario', field: 'nombre', align: 'left' },
  { name: 'rolNombre', label: 'Rol', field: 'rolNombre', align: 'left', style: 'width: 150px' },
  { name: 'activo', label: 'Estado', field: 'activo', align: 'left', style: 'width: 130px' },
  {
    name: 'fechaCreacionUtc',
    label: 'Registro',
    field: 'fechaCreacionUtc',
    align: 'left',
    style: 'width: 185px',
  },
  { name: 'acciones', label: 'Acciones', field: 'id', align: 'right', style: 'width: 175px' },
];

async function loadRoles(): Promise<void> {
  if (!canManageRoles.value) return;
  try {
    roles.value = await rolService.listRoles();
  } catch {
    // Opcional si el usuario no tiene roles:gestionar
  }
}

async function loadUsuarios(): Promise<void> {
  loading.value = true;
  try {
    const activo = statusFilter.value === 'all' ? null : statusFilter.value === 'active';
    const res = await usuarioService.list({
      activo,
      rolId: selectedRolId.value,
      search: search.value,
      page: page.value,
      pageSize,
    });
    usuarios.value = res.items;
    totalCount.value = res.totalCount;
    totalPages.value = res.totalPages;
  } catch (error) {
    $q.notify({
      type: 'negative',
      message: parseApiError(error, 'Error al cargar los usuarios.').message,
    });
  } finally {
    loading.value = false;
  }
}

function onFilterChange(): void {
  page.value = 1;
  void loadUsuarios();
}

async function openDetail(id: string): Promise<void> {
  detailDialogOpen.value = true;
  loadingDetail.value = true;
  detailUser.value = null;
  try {
    detailUser.value = await usuarioService.getById(id);
  } catch (error) {
    $q.notify({
      type: 'negative',
      message: parseApiError(error, 'No se pudo obtener el detalle del usuario.').message,
    });
    detailDialogOpen.value = false;
  } finally {
    loadingDetail.value = false;
  }
}

function openEdit(user: UsuarioListItem): void {
  targetUser.value = user;
  editForm.nombre = user.nombre;
  editForm.email = user.email;
  modalError.value = '';
  editDialogOpen.value = true;
}

async function submitEdit(): Promise<void> {
  if (!targetUser.value) return;
  saving.value = true;
  modalError.value = '';
  try {
    await usuarioService.update(targetUser.value.id, {
      nombre: editForm.nombre.trim(),
      email: editForm.email.trim(),
    });
    $q.notify({ type: 'positive', message: 'Usuario actualizado correctamente.' });
    editDialogOpen.value = false;
    await loadUsuarios();
    if (targetUser.value.id === authStore.user?.id) {
      await authStore.fetchProfile();
    }
  } catch (error) {
    modalError.value = parseApiError(error, 'No se pudo actualizar el usuario.').message;
  } finally {
    saving.value = false;
  }
}

function openAssignRole(user: UsuarioListItem): void {
  targetUser.value = user;
  assignedRolId.value = user.rolId;
  roleDialogOpen.value = true;
}

async function submitAssignRole(): Promise<void> {
  if (!targetUser.value || !assignedRolId.value) return;
  saving.value = true;
  try {
    await usuarioService.assignRole(targetUser.value.id, { rolId: assignedRolId.value });
    $q.notify({
      type: 'positive',
      message: 'Rol actualizado y refresh tokens del usuario revocados.',
    });
    roleDialogOpen.value = false;
    await loadUsuarios();
  } catch (error) {
    $q.notify({
      type: 'negative',
      message: parseApiError(error, 'No se pudo asignar el rol.').message,
    });
  } finally {
    saving.value = false;
  }
}

function confirmToggleStatus(user: UsuarioListItem): void {
  const actionLabel = user.activo ? 'desactivar' : 'activar';
  $q.dialog({
    title: user.activo ? 'Desactivar usuario' : 'Activar usuario',
    message: user.activo
      ? `¿Seguro que deseas desactivar a "${user.nombre}"? Se revocarán todos sus Refresh Tokens activos.`
      : `¿Deseas reactivar la cuenta de "${user.nombre}"?`,
    cancel: { label: 'Cancelar', flat: true, noCaps: true },
    ok: {
      label: actionLabel.charAt(0).toUpperCase() + actionLabel.slice(1),
      color: user.activo ? 'primary' : 'positive',
      unelevated: true,
      noCaps: true,
    },
    persistent: true,
  }).onOk(async () => {
    try {
      await usuarioService.toggleStatus(user.id);
      $q.notify({
        type: 'positive',
        message: user.activo
          ? 'Usuario desactivado y sesiones revocadas.'
          : 'Usuario activado correctamente.',
      });
      await loadUsuarios();
    } catch (error) {
      $q.notify({
        type: 'negative',
        message: parseApiError(error, 'No se pudo cambiar el estado del usuario.').message,
      });
    }
  });
}

onMounted(() => {
  void loadRoles();
  void loadUsuarios();
});
</script>
