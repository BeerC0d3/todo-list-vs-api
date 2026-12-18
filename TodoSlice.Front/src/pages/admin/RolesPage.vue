<template>
  <q-page class="q-pa-md q-pa-lg-lg">
    <div class="row items-center justify-between q-col-gutter-md q-mb-lg">
      <div>
        <div class="text-h5 ts-title">Roles y Permisos</div>
        <div class="text-caption ts-muted">
          Administra los roles personalizados y su matriz de permisos por módulo.
        </div>
      </div>

      <q-btn
        color="primary"
        unelevated
        no-caps
        icon="add"
        label="Nuevo Rol"
        style="border-radius: 12px"
        @click="openCreateRole"
      />
    </div>

    <!-- Tarjetas de roles -->
    <div v-if="loading" class="row q-col-gutter-lg">
      <div v-for="i in 3" :key="i" class="col-12 col-md-4">
        <q-skeleton height="210px" class="rounded-borders" />
      </div>
    </div>

    <div v-else class="row q-col-gutter-lg">
      <div v-for="rol in roles" :key="rol.id" class="col-12 col-md-6 col-lg-4">
        <div class="ts-card ts-card-hover q-pa-lg full-height column justify-between">
          <div>
            <div class="row items-start justify-between no-wrap q-mb-sm">
              <div>
                <div class="row items-center q-gutter-xs">
                  <span class="text-subtitle1 text-weight-bold ts-title">{{ rol.nombre }}</span>
                  <q-chip
                    v-if="rol.esSistema"
                    dense
                    size="sm"
                    color="red-1"
                    text-color="primary"
                    class="text-weight-semibold"
                  >
                    Sistema
                  </q-chip>
                </div>
                <div class="text-caption ts-muted q-mt-xs">
                  {{ rol.descripcion || 'Sin descripción.' }}
                </div>
              </div>

              <span class="ts-count-pill">{{ rol.cantidadUsuarios }} usr</span>
            </div>

            <q-separator class="q-my-md" />

            <div class="text-caption text-weight-semibold ts-muted q-mb-xs">
              Permisos ({{ rol.permisos.length }})
            </div>
            <div class="row q-gutter-xs">
              <q-chip
                v-for="perm in rol.permisos"
                :key="perm"
                dense
                size="sm"
                outline
                color="primary"
              >
                {{ perm }}
              </q-chip>
              <span v-if="rol.permisos.length === 0" class="text-caption ts-muted">
                Sin permisos asignados.
              </span>
            </div>
          </div>

          <div class="row items-center justify-between q-pt-md q-mt-md" style="border-top: 1px solid var(--ts-border)">
            <q-btn
              flat
              dense
              no-caps
              color="primary"
              icon="vpn_key"
              label="Permisos"
              @click="openPermissionsModal(rol)"
            />

            <div class="row q-gutter-xs">
              <q-btn
                flat
                round
                dense
                size="sm"
                icon="edit"
                color="secondary"
                @click="openEditRole(rol)"
              >
                <q-tooltip>Editar rol</q-tooltip>
              </q-btn>

              <q-btn
                unelevated
                size="xs"
                color="primary"
                icon="close"
                class="ts-action-sq"
                :disable="rol.esSistema || rol.cantidadUsuarios > 0"
                @click="confirmDeleteRole(rol)"
              >
                <q-tooltip>
                  {{
                    rol.esSistema
                      ? 'Los roles del sistema no se pueden eliminar'
                      : rol.cantidadUsuarios > 0
                        ? 'No se puede eliminar un rol con usuarios asignados'
                        : 'Eliminar rol'
                  }}
                </q-tooltip>
              </q-btn>
            </div>
          </div>
        </div>
      </div>
    </div>

    <!-- Modal Crear / Editar Rol -->
    <q-dialog v-model="roleDialogOpen">
      <q-card class="ts-card q-pa-sm" style="width: 460px; max-width: 94vw">
        <q-card-section class="row items-center justify-between q-pb-sm">
          <div class="text-h6 ts-title">
            {{ editingRole ? 'Editar Rol' : 'Crear Nuevo Rol' }}
          </div>
          <q-btn flat round dense icon="close" color="grey-7" v-close-popup />
        </q-card-section>

        <q-card-section>
          <q-banner v-if="modalError" rounded dense class="bg-red-1 text-primary q-mb-md">
            <template #avatar><q-icon name="error_outline" color="primary" /></template>
            {{ modalError }}
          </q-banner>

          <q-form class="q-gutter-md" @submit.prevent="submitRole">
            <div>
              <div class="text-caption text-weight-medium q-mb-xs">Nombre del rol *</div>
              <q-input
                v-model="roleForm.nombre"
                outlined
                dense
                class="ts-form-input"
                :disable="Boolean(editingRole?.esSistema)"
                :hint="editingRole?.esSistema ? 'El nombre de un rol de sistema no se puede cambiar.' : undefined"
                :rules="[
                  (v) => !!v?.trim() || 'El nombre del rol es obligatorio.',
                  (v) => v.trim().length <= 50 || 'Máximo 50 caracteres.',
                ]"
              />
            </div>

            <div>
              <div class="text-caption text-weight-medium q-mb-xs">Descripción</div>
              <q-input
                v-model="roleForm.descripcion"
                outlined
                dense
                type="textarea"
                rows="3"
                class="ts-form-input"
                counter
                maxlength="200"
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
                :label="editingRole ? 'Guardar cambios' : 'Crear rol'"
                :loading="saving"
              />
            </div>
          </q-form>
        </q-card-section>
      </q-card>
    </q-dialog>

    <!-- Modal Asignar Permisos (PUT /api/roles/{id}/permisos) -->
    <q-dialog v-model="permDialogOpen">
      <q-card class="ts-card q-pa-sm" style="width: 560px; max-width: 94vw">
        <q-card-section class="row items-center justify-between q-pb-sm">
          <div>
            <div class="text-h6 ts-title">Permisos de "{{ selectedRoleForPerms?.nombre }}"</div>
            <div class="text-caption ts-muted">
              Selecciona los permisos agrupados por módulo.
            </div>
          </div>
          <q-btn flat round dense icon="close" color="grey-7" v-close-popup />
        </q-card-section>

        <q-card-section style="max-height: 60vh; overflow-y: auto">
          <q-banner rounded dense class="bg-amber-1 text-dark q-mb-md">
            <template #avatar><q-icon name="warning_amber" color="warning" /></template>
            <span class="text-caption">
              Al actualizar los permisos de un rol, se revocarán los Refresh Tokens activos de todos
              los usuarios con ese rol.
            </span>
          </q-banner>

          <div v-for="group in permisosCatalog" :key="group.modulo" class="q-mb-md">
            <div class="text-subtitle2 text-weight-bold ts-title q-mb-xs">
              Módulo: {{ group.modulo }}
            </div>
            <div class="q-pl-xs">
              <q-checkbox
                v-for="perm in group.permisos"
                :key="perm.id"
                v-model="selectedPermisoIds"
                :val="perm.id"
                color="primary"
                class="full-width q-py-xs"
              >
                <div>
                  <div class="text-body2 text-weight-semibold">{{ perm.codigo }}</div>
                  <div class="text-caption ts-muted">{{ perm.descripcion }}</div>
                </div>
              </q-checkbox>
            </div>
          </div>
        </q-card-section>

        <q-card-actions align="right" class="q-pa-md">
          <q-btn flat no-caps label="Cancelar" color="grey-7" v-close-popup />
          <q-btn
            color="primary"
            unelevated
            no-caps
            style="border-radius: 10px"
            label="Guardar permisos"
            :loading="saving"
            @click="submitPermissions"
          />
        </q-card-actions>
      </q-card>
    </q-dialog>
  </q-page>
</template>

<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue';
import { useQuasar } from 'quasar';
import { rolService } from '@/services/rolService';
import type { PermisosPorModulo, RolItem } from '@/types/api';
import { parseApiError } from '@/utils/errorHandler';

const $q = useQuasar();

const roles = ref<RolItem[]>([]);
const permisosCatalog = ref<PermisosPorModulo[]>([]);
const loading = ref(false);
const saving = ref(false);
const modalError = ref('');

const roleDialogOpen = ref(false);
const editingRole = ref<RolItem | null>(null);
const roleForm = reactive({ nombre: '', descripcion: '' });

const permDialogOpen = ref(false);
const selectedRoleForPerms = ref<RolItem | null>(null);
const selectedPermisoIds = ref<string[]>([]);

async function loadData(): Promise<void> {
  loading.value = true;
  try {
    const [rolesData, permisosData] = await Promise.all([
      rolService.listRoles(),
      rolService.listPermisos(),
    ]);
    roles.value = rolesData;
    permisosCatalog.value = permisosData;
  } catch (error) {
    $q.notify({
      type: 'negative',
      message: parseApiError(error, 'Error al cargar roles y permisos.').message,
    });
  } finally {
    loading.value = false;
  }
}

function openCreateRole(): void {
  editingRole.value = null;
  roleForm.nombre = '';
  roleForm.descripcion = '';
  modalError.value = '';
  roleDialogOpen.value = true;
}

function openEditRole(rol: RolItem): void {
  editingRole.value = rol;
  roleForm.nombre = rol.nombre;
  roleForm.descripcion = rol.descripcion ?? '';
  modalError.value = '';
  roleDialogOpen.value = true;
}

async function submitRole(): Promise<void> {
  saving.value = true;
  modalError.value = '';
  try {
    const payload = {
      nombre: roleForm.nombre.trim(),
      descripcion: roleForm.descripcion.trim() ? roleForm.descripcion.trim() : null,
    };

    if (editingRole.value) {
      await rolService.updateRol(editingRole.value.id, payload);
      $q.notify({ type: 'positive', message: 'Rol actualizado correctamente.' });
    } else {
      await rolService.createRol(payload);
      $q.notify({ type: 'positive', message: 'Rol creado correctamente.' });
    }

    roleDialogOpen.value = false;
    await loadData();
  } catch (error) {
    modalError.value = parseApiError(error, 'No se pudo guardar el rol.').message;
  } finally {
    saving.value = false;
  }
}

function openPermissionsModal(rol: RolItem): void {
  selectedRoleForPerms.value = rol;
  const codeSet = new Set(rol.permisos);
  const matchedIds: string[] = [];
  for (const group of permisosCatalog.value) {
    for (const perm of group.permisos) {
      if (codeSet.has(perm.codigo)) {
        matchedIds.push(perm.id);
      }
    }
  }
  selectedPermisoIds.value = matchedIds;
  permDialogOpen.value = true;
}

async function submitPermissions(): Promise<void> {
  if (!selectedRoleForPerms.value) return;
  saving.value = true;
  try {
    await rolService.assignPermisos(selectedRoleForPerms.value.id, {
      permisoIds: selectedPermisoIds.value,
    });
    $q.notify({
      type: 'positive',
      message: 'Permisos actualizados y Refresh Tokens de los usuarios afectados revocados.',
    });
    permDialogOpen.value = false;
    await loadData();
  } catch (error) {
    $q.notify({
      type: 'negative',
      message: parseApiError(error, 'No se pudieron asignar los permisos.').message,
    });
  } finally {
    saving.value = false;
  }
}

function confirmDeleteRole(rol: RolItem): void {
  $q.dialog({
    title: 'Eliminar rol',
    message: `¿Seguro que deseas eliminar el rol "${rol.nombre}"?`,
    cancel: { label: 'Cancelar', flat: true, noCaps: true },
    ok: { label: 'Eliminar', color: 'primary', unelevated: true, noCaps: true },
    persistent: true,
  }).onOk(async () => {
    try {
      await rolService.deleteRol(rol.id);
      $q.notify({ type: 'info', message: 'Rol eliminado correctamente.' });
      await loadData();
    } catch (error) {
      $q.notify({
        type: 'negative',
        message: parseApiError(error, 'No se pudo eliminar el rol.').message,
      });
    }
  });
}

onMounted(() => {
  void loadData();
});
</script>
