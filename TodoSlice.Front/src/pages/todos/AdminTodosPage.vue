<template>
  <q-page class="q-pa-md q-pa-lg-lg">
    <div class="row items-center justify-between q-col-gutter-md q-mb-lg">
      <div>
        <div class="text-h5 ts-title">Todas las Tareas (Vista Global)</div>
        <div class="text-caption ts-muted">
          Supervisión de tareas de todos los usuarios del sistema.
        </div>
      </div>
      <span class="ts-count-pill">{{ totalCount }} tareas encontradas</span>
    </div>

    <!-- Filtros -->
    <div class="ts-card q-pa-md q-mb-lg">
      <div class="row items-center q-col-gutter-md">
        <div class="col-12 col-md-4">
          <q-input
            v-model="search"
            dense
            borderless
            placeholder="Buscar título o descripción..."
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

        <div v-if="canReadUsers" class="col-12 col-md-4">
          <q-select
            v-model="selectedUsuarioId"
            :options="userOptions"
            option-value="value"
            option-label="label"
            emit-value
            map-options
            outlined
            dense
            clearable
            label="Filtrar por usuario"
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
              { label: 'Todas', value: 'all' },
              { label: 'Pendientes', value: 'pending' },
              { label: 'Completadas', value: 'completed' },
            ]"
            @update:model-value="onFilterChange"
          />
        </div>
      </div>
    </div>

    <!-- Tabla global -->
    <q-table
      flat
      :rows="todos"
      :columns="columns"
      row-key="id"
      :loading="loading"
      hide-pagination
      :rows-per-page-options="[0]"
      class="ts-table"
      no-data-label="No se encontraron tareas."
    >
      <template #body-cell-estado="props">
        <q-td :props="props">
          <q-chip
            dense
            :color="props.row.estaCompletada ? 'green-1' : 'red-1'"
            :text-color="props.row.estaCompletada ? 'positive' : 'primary'"
            :icon="props.row.estaCompletada ? 'check_circle' : 'schedule'"
            class="text-weight-medium"
          >
            {{ props.row.estaCompletada ? 'Completada' : 'Pendiente' }}
          </q-chip>
        </q-td>
      </template>

      <template #body-cell-titulo="props">
        <q-td :props="props">
          <div class="text-weight-semibold">{{ props.row.titulo }}</div>
          <div v-if="props.row.descripcion" class="text-caption ts-muted ellipsis" style="max-width: 340px">
            {{ props.row.descripcion }}
          </div>
        </q-td>
      </template>

      <template #body-cell-usuario="props">
        <q-td :props="props">
          <div class="row items-center no-wrap q-gutter-sm">
            <UserAvatar :name="props.row.usuarioNombre" :size="30" />
            <div>
              <div class="text-caption text-weight-semibold">{{ props.row.usuarioNombre }}</div>
              <div class="text-caption ts-muted" style="font-size: 0.72rem">
                {{ props.row.usuarioEmail }}
              </div>
            </div>
          </div>
        </q-td>
      </template>

      <template #body-cell-fechaCreacionUtc="props">
        <q-td :props="props" class="ts-muted">
          {{ formatDateTime(props.row.fechaCreacionUtc) }}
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
        @update:model-value="loadAdminTodos"
      />
    </div>
  </q-page>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useQuasar, type QTableColumn } from 'quasar';
import { useAuthStore } from '@/stores/authStore';
import { todoService } from '@/services/todoService';
import { usuarioService } from '@/services/usuarioService';
import { PERMISSIONS, type TodoAdminItem } from '@/types/api';
import { formatDateTime } from '@/utils/formatters';
import { parseApiError } from '@/utils/errorHandler';
import UserAvatar from '@/components/UserAvatar.vue';

const $q = useQuasar();
const authStore = useAuthStore();

const todos = ref<TodoAdminItem[]>([]);
const loading = ref(false);
const search = ref('');
const statusFilter = ref<'all' | 'pending' | 'completed'>('all');
const selectedUsuarioId = ref<string | null>(null);
const userOptions = ref<Array<{ label: string; value: string }>>([]);

const page = ref(1);
const pageSize = 10;
const totalCount = ref(0);
const totalPages = ref(0);

const canReadUsers = computed(() => authStore.hasPermission(PERMISSIONS.USERS.READ));

const columns: QTableColumn[] = [
  { name: 'estado', label: 'Estado', field: 'estaCompletada', align: 'left', style: 'width: 140px' },
  { name: 'titulo', label: 'Tarea', field: 'titulo', align: 'left' },
  { name: 'usuario', label: 'Propietario', field: 'usuarioNombre', align: 'left' },
  {
    name: 'fechaCreacionUtc',
    label: 'Creada',
    field: 'fechaCreacionUtc',
    align: 'left',
    style: 'width: 185px',
  },
];

async function loadUsersForFilter(): Promise<void> {
  if (!canReadUsers.value) return;
  try {
    const res = await usuarioService.list({ page: 1, pageSize: 100 });
    userOptions.value = res.items.map((u) => ({
      label: `${u.nombre} (${u.email})`,
      value: u.id,
    }));
  } catch {
    // Opcional si no puede cargar usuarios
  }
}

async function loadAdminTodos(): Promise<void> {
  loading.value = true;
  try {
    const completada =
      statusFilter.value === 'all' ? null : statusFilter.value === 'completed';

    const res = await todoService.listAdmin({
      usuarioId: selectedUsuarioId.value,
      completada,
      search: search.value,
      page: page.value,
      pageSize,
    });

    todos.value = res.items;
    totalCount.value = res.totalCount;
    totalPages.value = res.totalPages;
  } catch (error) {
    $q.notify({
      type: 'negative',
      message: parseApiError(error, 'Error al cargar las tareas globales.').message,
    });
  } finally {
    loading.value = false;
  }
}

function onFilterChange(): void {
  page.value = 1;
  void loadAdminTodos();
}

onMounted(() => {
  void loadUsersForFilter();
  void loadAdminTodos();
});
</script>
