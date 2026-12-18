<template>
  <q-page class="q-pa-md q-pa-lg-lg">
    <!-- Encabezado y botón crear -->
    <div class="row items-center justify-between q-col-gutter-md q-mb-lg">
      <div>
        <div class="text-h5 ts-title">Mis Tareas</div>
        <div class="text-caption ts-muted">
          Administra, filtra y completa tus tareas personales.
        </div>
      </div>

      <q-btn
        v-if="canCreate"
        color="primary"
        unelevated
        no-caps
        icon="add"
        label="Nueva Tarea"
        style="border-radius: 12px"
        @click="openCreate"
      />
    </div>

    <!-- Barra de filtros -->
    <div class="ts-card q-pa-md q-mb-lg">
      <div class="row items-center q-col-gutter-md">
        <div class="col-12 col-md-5">
          <q-input
            v-model="search"
            dense
            borderless
            placeholder="Buscar por título o descripción..."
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

        <div class="col-12 col-md-5">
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

        <div class="col-12 col-md-2 text-right">
          <span class="ts-count-pill">{{ totalCount }} registros</span>
        </div>
      </div>
    </div>

    <!-- Tabla de tareas -->
    <q-table
      flat
      :rows="todos"
      :columns="columns"
      row-key="id"
      :loading="loading"
      hide-pagination
      :rows-per-page-options="[0]"
      class="ts-table"
      no-data-label="No se encontraron tareas con los filtros actuales."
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
          <div
            class="text-weight-semibold cursor-pointer"
            :class="{ 'text-strike ts-muted': props.row.estaCompletada }"
            @click="openDetail(props.row.id)"
          >
            {{ props.row.titulo }}
          </div>
          <div v-if="props.row.descripcion" class="text-caption ts-muted ellipsis" style="max-width: 360px">
            {{ props.row.descripcion }}
          </div>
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
              <q-tooltip>Ver detalle</q-tooltip>
            </q-btn>

            <q-btn
              v-if="canUpdate"
              unelevated
              size="xs"
              :color="props.row.estaCompletada ? 'amber-8' : 'positive'"
              :icon="props.row.estaCompletada ? 'undo' : 'check'"
              class="ts-action-sq"
              @click="toggleStatus(props.row)"
            >
              <q-tooltip>
                {{ props.row.estaCompletada ? 'Marcar como pendiente' : 'Marcar como completada' }}
              </q-tooltip>
            </q-btn>

            <q-btn
              v-if="canUpdate"
              flat
              round
              dense
              size="sm"
              icon="edit"
              color="secondary"
              @click="openEdit(props.row)"
            >
              <q-tooltip>Editar</q-tooltip>
            </q-btn>

            <q-btn
              v-if="canDelete"
              unelevated
              size="xs"
              color="primary"
              icon="close"
              class="ts-action-sq"
              @click="confirmDelete(props.row)"
            >
              <q-tooltip>Eliminar</q-tooltip>
            </q-btn>
          </div>
        </q-td>
      </template>
    </q-table>

    <!-- Paginación -->
    <div v-if="totalPages > 1" class="row justify-center q-mt-lg">
      <q-pagination
        v-model="page"
        :max="totalPages"
        direction-links
        boundary-links
        color="primary"
        active-design="unelevated"
        active-color="primary"
        @update:model-value="loadTodos"
      />
    </div>

    <!-- Modal Crear / Editar -->
    <TodoFormDialog
      v-model="formDialogOpen"
      :todo="selectedTodo"
      @saved="loadTodos"
    />

    <!-- Modal Detalle (GET /api/todos/{id}) -->
    <q-dialog v-model="detailDialogOpen">
      <q-card class="ts-card q-pa-sm" style="width: 480px; max-width: 94vw">
        <q-card-section class="row items-center justify-between q-pb-sm">
          <div class="text-h6 ts-title">Detalle de Tarea</div>
          <q-btn flat round dense icon="close" color="grey-7" v-close-popup />
        </q-card-section>

        <q-card-section v-if="loadingDetail" class="q-py-lg flex flex-center">
          <q-spinner color="primary" size="36px" />
        </q-card-section>

        <q-card-section v-else-if="detailTodo" class="q-gutter-y-sm">
          <q-chip
            dense
            :color="detailTodo.estaCompletada ? 'green-1' : 'red-1'"
            :text-color="detailTodo.estaCompletada ? 'positive' : 'primary'"
            :icon="detailTodo.estaCompletada ? 'check_circle' : 'schedule'"
          >
            {{ detailTodo.estaCompletada ? 'Completada' : 'Pendiente' }}
          </q-chip>

          <div class="text-subtitle1 text-weight-bold ts-title">{{ detailTodo.titulo }}</div>
          <div class="text-body2 ts-muted">
            {{ detailTodo.descripcion || 'Sin descripción adicional.' }}
          </div>

          <q-separator class="q-my-md" />

          <div class="row q-col-gutter-sm text-caption">
            <div class="col-6">
              <div class="ts-muted">Creada el</div>
              <div class="text-weight-medium">{{ formatDateTime(detailTodo.fechaCreacionUtc) }}</div>
            </div>
            <div class="col-6">
              <div class="ts-muted">Última actualización</div>
              <div class="text-weight-medium">
                {{ formatDateTime(detailTodo.fechaActualizacionUtc) }}
              </div>
            </div>
          </div>
        </q-card-section>
      </q-card>
    </q-dialog>
  </q-page>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useQuasar, type QTableColumn } from 'quasar';
import { useAuthStore } from '@/stores/authStore';
import { todoService } from '@/services/todoService';
import { PERMISSIONS, type TodoItem } from '@/types/api';
import { formatDateTime } from '@/utils/formatters';
import { parseApiError } from '@/utils/errorHandler';
import TodoFormDialog from '@/components/TodoFormDialog.vue';

const $q = useQuasar();
const authStore = useAuthStore();

const todos = ref<TodoItem[]>([]);
const loading = ref(false);
const search = ref('');
const statusFilter = ref<'all' | 'pending' | 'completed'>('all');
const page = ref(1);
const pageSize = 10;
const totalCount = ref(0);
const totalPages = ref(0);

const formDialogOpen = ref(false);
const selectedTodo = ref<TodoItem | null>(null);

const detailDialogOpen = ref(false);
const loadingDetail = ref(false);
const detailTodo = ref<TodoItem | null>(null);

const canCreate = computed(() => authStore.hasPermission(PERMISSIONS.TODOS.CREATE));
const canUpdate = computed(() => authStore.hasPermission(PERMISSIONS.TODOS.UPDATE));
const canDelete = computed(() => authStore.hasPermission(PERMISSIONS.TODOS.DELETE));

const columns: QTableColumn[] = [
  { name: 'estado', label: 'Estado', field: 'estaCompletada', align: 'left', style: 'width: 140px' },
  { name: 'titulo', label: 'Tarea', field: 'titulo', align: 'left' },
  {
    name: 'fechaCreacionUtc',
    label: 'Creada',
    field: 'fechaCreacionUtc',
    align: 'left',
    style: 'width: 185px',
  },
  { name: 'acciones', label: 'Acciones', field: 'id', align: 'right', style: 'width: 165px' },
];

async function loadTodos(): Promise<void> {
  loading.value = true;
  try {
    const completada =
      statusFilter.value === 'all' ? null : statusFilter.value === 'completed';

    const res = await todoService.listMine({
      completada,
      search: search.value,
      page: page.value,
      pageSize,
    });

    todos.value = res.items;
    totalCount.value = res.totalCount;
    totalPages.value = res.totalPages;
    void authStore.refreshPendingTodosCount();
  } catch (error) {
    $q.notify({
      type: 'negative',
      message: parseApiError(error, 'Error al cargar las tareas.').message,
    });
  } finally {
    loading.value = false;
  }
}

function onFilterChange(): void {
  page.value = 1;
  void loadTodos();
}

function openCreate(): void {
  selectedTodo.value = null;
  formDialogOpen.value = true;
}

function openEdit(item: TodoItem): void {
  selectedTodo.value = item;
  formDialogOpen.value = true;
}

async function openDetail(id: string): Promise<void> {
  detailDialogOpen.value = true;
  loadingDetail.value = true;
  detailTodo.value = null;
  try {
    detailTodo.value = await todoService.getById(id);
  } catch (error) {
    $q.notify({
      type: 'negative',
      message: parseApiError(error, 'No se pudo obtener el detalle de la tarea.').message,
    });
    detailDialogOpen.value = false;
  } finally {
    loadingDetail.value = false;
  }
}

async function toggleStatus(item: TodoItem): Promise<void> {
  try {
    await todoService.toggleStatus(item.id);
    $q.notify({
      type: 'positive',
      message: item.estaCompletada
        ? 'Tarea marcada como pendiente.'
        : 'Tarea marcada como completada.',
    });
    await loadTodos();
  } catch (error) {
    $q.notify({
      type: 'negative',
      message: parseApiError(error, 'No se pudo cambiar el estado.').message,
    });
  }
}

function confirmDelete(item: TodoItem): void {
  $q.dialog({
    title: 'Eliminar tarea',
    message: `¿Seguro que deseas eliminar "${item.titulo}"?`,
    cancel: { label: 'Cancelar', flat: true, noCaps: true },
    ok: { label: 'Eliminar', color: 'primary', unelevated: true, noCaps: true },
    persistent: true,
  }).onOk(async () => {
    try {
      await todoService.remove(item.id);
      $q.notify({ type: 'info', message: 'Tarea eliminada correctamente.' });
      await loadTodos();
    } catch (error) {
      $q.notify({
        type: 'negative',
        message: parseApiError(error, 'No se pudo eliminar la tarea.').message,
      });
    }
  });
}

onMounted(() => {
  void loadTodos();
});
</script>
