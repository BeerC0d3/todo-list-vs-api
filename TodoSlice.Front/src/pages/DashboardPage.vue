<template>
  <q-page class="q-pa-md q-pa-lg-lg">
    <div class="row q-col-gutter-lg">
      <!-- Columna principal central -->
      <div class="col-12 col-xl-9">
        <!-- Hero Card: Avatar con anillo multicolor + Puntaje + Rating estrellas -->
        <div class="ts-card q-pa-lg q-mb-lg">
          <div class="row items-center justify-between q-col-gutter-md">
            <div class="col-12 col-md-8 row items-center no-wrap q-gutter-md">
              <UserAvatar :name="authStore.user?.nombre" :size="68" show-ring />
              <div class="hero-score ts-title">{{ productivityScore }}</div>
              <div>
                <div class="text-subtitle1 text-weight-bold ts-title" style="line-height: 1.25">
                  Nivel de productividad<br />en tus tareas
                </div>
                <div class="text-caption ts-muted q-mt-xs">
                  ¡Sigue así y completa tus objetivos diarios!
                </div>
              </div>
            </div>

            <div class="col-12 col-md-4 column items-end justify-center">
              <div class="text-caption ts-muted">Desempeño</div>
              <div class="text-h4 text-weight-bold ts-title" style="line-height: 1.15">
                {{ ratingDisplay }}
              </div>
              <div class="row items-center q-gutter-xs q-mt-xs">
                <q-icon
                  v-for="n in 5"
                  :key="n"
                  :name="n <= Math.round(ratingValue) ? 'star' : 'star_outline'"
                  color="warning"
                  size="18px"
                />
              </div>
            </div>
          </div>
        </div>

        <!-- Fila media: 2 tarjetas (Tus métricas + Actividad reciente) -->
        <div class="row q-col-gutter-lg q-mb-lg">
          <!-- Tarjeta izquierda: Tus métricas (estilo "Your skills") -->
          <div class="col-12 col-md-6">
            <div class="ts-card q-pa-lg full-height column justify-between">
              <div class="row items-center justify-between q-mb-md">
                <div class="text-subtitle1 text-weight-semibold ts-title">Tus métricas</div>
                <router-link
                  v-if="canReadTodos"
                  :to="{ name: 'todos' }"
                  class="ts-see-more"
                >
                  Ver más <q-icon name="arrow_forward" size="14px" />
                </router-link>
              </div>

              <div class="row items-center q-col-gutter-md">
                <!-- Donut multicolor -->
                <div class="col-12 col-sm-5 flex flex-center">
                  <div class="donut-container flex flex-center">
                    <svg width="136" height="136" viewBox="0 0 120 120">
                      <circle
                        cx="60"
                        cy="60"
                        r="50"
                        fill="none"
                        stroke="#F1F5F9"
                        stroke-width="8"
                      />
                      <circle
                        cx="60"
                        cy="60"
                        r="50"
                        fill="none"
                        stroke="#E30613"
                        stroke-width="8"
                        stroke-linecap="round"
                        stroke-dasharray="95 220"
                        transform="rotate(-90 60 60)"
                      />
                      <circle
                        cx="60"
                        cy="60"
                        r="50"
                        fill="none"
                        stroke="#F5B700"
                        stroke-width="8"
                        stroke-linecap="round"
                        stroke-dasharray="68 247"
                        stroke-dashoffset="-104"
                        transform="rotate(-90 60 60)"
                      />
                      <circle
                        cx="60"
                        cy="60"
                        r="50"
                        fill="none"
                        stroke="#00B4D8"
                        stroke-width="8"
                        stroke-linecap="round"
                        stroke-dasharray="72 243"
                        stroke-dashoffset="-182"
                        transform="rotate(-90 60 60)"
                      />
                      <circle
                        cx="60"
                        cy="60"
                        r="50"
                        fill="none"
                        stroke="#8B2FC9"
                        stroke-width="8"
                        stroke-linecap="round"
                        stroke-dasharray="46 269"
                        stroke-dashoffset="-262"
                        transform="rotate(-90 60 60)"
                      />
                    </svg>
                    <div class="donut-center text-center">
                      <div class="text-h4 text-weight-bold ts-title" style="line-height: 1">
                        {{ productivityScore }}
                      </div>
                      <div class="text-caption ts-muted">Puntos</div>
                    </div>
                  </div>
                </div>

                <!-- Barras de progreso con puntos de color -->
                <div class="col-12 col-sm-7 q-gutter-y-sm">
                  <div v-for="metric in metricBars" :key="metric.label">
                    <div class="row items-center justify-between q-mb-xs">
                      <div class="row items-center q-gutter-xs">
                        <span class="metric-dot" :style="{ backgroundColor: metric.color }" />
                        <span class="text-caption text-weight-medium">{{ metric.label }}</span>
                      </div>
                      <span class="text-caption ts-muted">{{ metric.percent }}%</span>
                    </div>
                    <q-linear-progress
                      :value="metric.percent / 100"
                      rounded
                      size="6px"
                      track-color="grey-3"
                      :style="{ color: metric.color }"
                    />
                  </div>
                </div>
              </div>
            </div>
          </div>

          <!-- Tarjeta derecha: Actividad reciente (estilo "Your Ratings") -->
          <div class="col-12 col-md-6">
            <div class="ts-card q-pa-lg full-height column justify-between">
              <div class="row items-center justify-between q-mb-md">
                <div class="text-subtitle1 text-weight-semibold ts-title">Resumen de actividad</div>
                <router-link
                  v-if="canReadTodos"
                  :to="{ name: 'todos' }"
                  class="ts-see-more"
                >
                  Ver más <q-icon name="arrow_forward" size="14px" />
                </router-link>
              </div>

              <div class="row items-center q-col-gutter-md">
                <div class="col-12 col-sm-5 text-center">
                  <div class="row items-baseline justify-center">
                    <span class="text-h3 text-weight-bold ts-title">{{ ratingDisplay }}</span>
                    <span class="text-subtitle1 ts-muted q-ml-xs">/5</span>
                  </div>
                  <div class="row items-center justify-center q-gutter-xs q-my-xs">
                    <q-icon
                      v-for="n in 5"
                      :key="n"
                      :name="n <= Math.round(ratingValue) ? 'star' : 'star_outline'"
                      color="warning"
                      size="18px"
                    />
                  </div>
                  <div class="text-caption q-mt-xs">
                    <strong class="ts-title">{{ completedCount }}</strong>
                    <span style="color: var(--ts-red)" class="q-ml-xs text-weight-medium">
                      Tareas completadas
                    </span>
                  </div>
                </div>

                <div class="col-12 col-sm-7">
                  <div v-if="loading" class="q-gutter-y-sm">
                    <q-skeleton v-for="i in 3" :key="i" type="rect" height="40px" />
                  </div>
                  <div v-else-if="recentTodos.length === 0" class="text-caption ts-muted text-center q-py-md">
                    Aún no hay tareas registradas.
                  </div>
                  <div v-else class="q-gutter-y-sm">
                    <div
                      v-for="todo in recentTodos"
                      :key="todo.id"
                      class="row items-center no-wrap q-gutter-sm"
                    >
                      <q-avatar
                        size="34px"
                        :color="todo.estaCompletada ? 'green-1' : 'red-1'"
                        :text-color="todo.estaCompletada ? 'positive' : 'primary'"
                      >
                        <q-icon :name="todo.estaCompletada ? 'check' : 'schedule'" size="18px" />
                      </q-avatar>
                      <div class="col ellipsis">
                        <div class="text-caption text-weight-semibold ellipsis">{{ todo.titulo }}</div>
                        <div class="text-caption ts-muted" style="font-size: 0.72rem">
                          {{ formatShortDate(todo.fechaCreacionUtc) }} ·
                          {{ todo.estaCompletada ? 'Completada' : 'Pendiente' }}
                        </div>
                      </div>
                    </div>
                  </div>
                </div>
              </div>
            </div>
          </div>
        </div>

        <!-- Sección inferior: Accesos rápidos (estilo "Recommended skills") -->
        <div>
          <div class="row items-center justify-between q-mb-md">
            <div class="row items-center q-gutter-xs">
              <span class="text-subtitle1 text-weight-semibold ts-title">Accesos rápidos</span>
              <q-icon name="help_outline" size="16px" color="grey-6">
                <q-tooltip>Acciones frecuentes según tus permisos activos</q-tooltip>
              </q-icon>
            </div>
          </div>

          <div class="row q-col-gutter-md">
            <div v-for="card in quickCards" :key="card.title" class="col-12 col-sm-4">
              <div
                class="ts-card ts-card-hover q-pa-md row items-center no-wrap cursor-pointer"
                @click="card.action()"
              >
                <div class="quick-icon-box flex flex-center q-mr-md">
                  <q-icon :name="card.icon" size="24px" color="dark" />
                </div>
                <div class="col">
                  <div class="text-caption ts-muted">{{ card.subtitle }}</div>
                  <div class="row items-center justify-between">
                    <span class="text-body2 text-weight-bold ts-title">{{ card.title }}</span>
                    <q-icon name="arrow_forward" size="16px" color="dark" />
                  </div>
                </div>
              </div>
            </div>
          </div>
        </div>
      </div>

      <!-- Panel derecho: Tareas Pendientes (estilo panel "Requests" de la imagen) -->
      <div class="col-12 col-xl-3">
        <div class="ts-card q-pa-md full-height column">
          <!-- Buscador pill -->
          <q-input
            v-model="rightSearch"
            dense
            borderless
            placeholder="Buscar pendientes..."
            class="ts-search-input q-mb-md"
            clearable
          >
            <template #prepend>
              <q-icon name="search" color="grey-6" size="18px" />
            </template>
          </q-input>

          <!-- Encabezado Pendientes + Badge -->
          <div class="row items-center justify-between q-mb-md">
            <div class="row items-center q-gutter-xs">
              <span class="text-subtitle2 text-weight-bold ts-title">Pendientes</span>
              <span class="ts-count-pill">{{ pendingCount }}</span>
            </div>
            <q-btn
              flat
              round
              dense
              icon="tune"
              color="grey-7"
              size="sm"
              @click="loadDashboardData"
            >
              <q-tooltip>Actualizar lista</q-tooltip>
            </q-btn>
          </div>

          <!-- Lista de tareas pendientes -->
          <div v-if="loading" class="q-gutter-y-sm col">
            <q-skeleton v-for="i in 4" :key="i" height="84px" class="rounded-borders" />
          </div>

          <div
            v-else-if="filteredPendingTodos.length === 0"
            class="col flex flex-center column text-center q-py-xl"
          >
            <q-icon name="task_alt" size="42px" color="positive" class="q-mb-sm" />
            <div class="text-body2 text-weight-medium ts-title">¡Todo al día!</div>
            <div class="text-caption ts-muted">No tienes tareas pendientes.</div>
          </div>

          <div v-else class="col q-gutter-y-sm">
            <div
              v-for="item in filteredPendingTodos"
              :key="item.id"
              class="pending-item-card q-pa-sm"
            >
              <div class="row items-start no-wrap q-gutter-sm">
                <q-avatar
                  rounded
                  size="38px"
                  color="red-1"
                  text-color="primary"
                  class="text-weight-bold"
                >
                  {{ getInitials(item.titulo) }}
                </q-avatar>
                <div class="col ellipsis">
                  <div class="text-caption text-weight-bold ellipsis" style="color: var(--ts-red)">
                    {{ item.titulo }}
                  </div>
                  <div class="text-caption ts-muted ellipsis" style="font-size: 0.72rem">
                    {{ item.descripcion || formatShortDate(item.fechaCreacionUtc) }}
                  </div>
                </div>
              </div>

              <div class="row items-center justify-between q-mt-sm">
                <span class="text-caption text-weight-medium" style="color: var(--ts-red); font-size: 0.72rem">
                  <q-icon name="schedule" size="13px" class="q-mr-xs" />
                  {{ formatShortDate(item.fechaCreacionUtc) }}
                </span>

                <div class="row q-gutter-xs">
                  <q-btn
                    v-if="canDeleteTodos"
                    unelevated
                    color="primary"
                    icon="close"
                    size="xs"
                    class="ts-action-sq"
                    @click="confirmDelete(item)"
                  >
                    <q-tooltip>Eliminar tarea</q-tooltip>
                  </q-btn>
                  <q-btn
                    v-if="canUpdateTodos"
                    unelevated
                    color="positive"
                    icon="check"
                    size="xs"
                    class="ts-action-sq"
                    @click="markCompleted(item)"
                  >
                    <q-tooltip>Marcar como completada</q-tooltip>
                  </q-btn>
                </div>
              </div>
            </div>
          </div>

          <div v-if="canReadTodos" class="text-center q-pt-md">
            <router-link :to="{ name: 'todos' }" class="ts-see-more">
              Ver todas
            </router-link>
          </div>
        </div>
      </div>
    </div>

    <!-- Modal rápido para crear tarea -->
    <TodoFormDialog v-model="createDialogOpen" @saved="loadDashboardData" />
  </q-page>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import { useQuasar } from 'quasar';
import { useAuthStore } from '@/stores/authStore';
import { todoService } from '@/services/todoService';
import { PERMISSIONS, type TodoItem } from '@/types/api';
import { formatShortDate, getInitials } from '@/utils/formatters';
import { parseApiError } from '@/utils/errorHandler';
import UserAvatar from '@/components/UserAvatar.vue';
import TodoFormDialog from '@/components/TodoFormDialog.vue';

const router = useRouter();
const $q = useQuasar();
const authStore = useAuthStore();

const loading = ref(false);
const allRecent = ref<TodoItem[]>([]);
const pendingTodos = ref<TodoItem[]>([]);
const totalCount = ref(0);
const completedCount = ref(0);
const pendingCount = ref(0);
const rightSearch = ref('');
const createDialogOpen = ref(false);

const canReadTodos = computed(() => authStore.hasPermission(PERMISSIONS.TODOS.READ));
const canCreateTodos = computed(() => authStore.hasPermission(PERMISSIONS.TODOS.CREATE));
const canUpdateTodos = computed(() => authStore.hasPermission(PERMISSIONS.TODOS.UPDATE));
const canDeleteTodos = computed(() => authStore.hasPermission(PERMISSIONS.TODOS.DELETE));

const completionPercent = computed(() => {
  if (totalCount.value === 0) return 0;
  return Math.round((completedCount.value / totalCount.value) * 100);
});

const pendingPercent = computed(() => {
  if (totalCount.value === 0) return 0;
  return Math.round((pendingCount.value / totalCount.value) * 100);
});

const productivityScore = computed(() => {
  if (totalCount.value === 0) return 100;
  return completionPercent.value;
});

const ratingValue = computed(() => {
  if (totalCount.value === 0) return 5.0;
  return Number(((completionPercent.value / 100) * 5).toFixed(1));
});

const ratingDisplay = computed(() => ratingValue.value.toFixed(1));

const permissionsPercent = computed(() => {
  const totalDefined = 8;
  return Math.min(100, Math.round((authStore.permissions.length / totalDefined) * 100));
});

const metricBars = computed(() => [
  { label: 'Completadas', percent: completionPercent.value, color: '#E30613' },
  { label: 'Pendientes', percent: pendingPercent.value, color: '#F5B700' },
  { label: 'Permisos', percent: permissionsPercent.value, color: '#00B4D8' },
  { label: 'Seguridad JWT', percent: 100, color: '#8B2FC9' },
]);

const recentTodos = computed(() => allRecent.value.slice(0, 3));

const filteredPendingTodos = computed(() => {
  const q = rightSearch.value?.trim().toLowerCase() || '';
  if (!q) return pendingTodos.value.slice(0, 5);
  return pendingTodos.value
    .filter(
      (t) =>
        t.titulo.toLowerCase().includes(q) ||
        (t.descripcion && t.descripcion.toLowerCase().includes(q)),
    )
    .slice(0, 5);
});

const quickCards = computed(() => {
  const cards: Array<{ title: string; subtitle: string; icon: string; action: () => void }> = [];

  if (canCreateTodos.value) {
    cards.push({
      subtitle: 'Productividad',
      title: 'Nueva Tarea',
      icon: 'add_task',
      action: () => {
        createDialogOpen.value = true;
      },
    });
  }

  cards.push({
    subtitle: 'Cuenta y Tokens',
    title: 'Mi Perfil',
    icon: 'verified_user',
    action: () => {
      void router.push({ name: 'profile' });
    },
  });

  if (authStore.hasPermission(PERMISSIONS.USERS.READ)) {
    cards.push({
      subtitle: 'Administración',
      title: 'Gestionar Usuarios',
      icon: 'group',
      action: () => {
        void router.push({ name: 'admin-users' });
      },
    });
  } else if (authStore.hasPermission(PERMISSIONS.ROLES.MANAGE)) {
    cards.push({
      subtitle: 'Seguridad',
      title: 'Roles y Permisos',
      icon: 'admin_panel_settings',
      action: () => {
        void router.push({ name: 'admin-roles' });
      },
    });
  } else if (canReadTodos.value) {
    cards.push({
      subtitle: 'Listado completo',
      title: 'Ver Mis Tareas',
      icon: 'checklist',
      action: () => {
        void router.push({ name: 'todos' });
      },
    });
  }

  return cards.slice(0, 3);
});

async function loadDashboardData(): Promise<void> {
  if (!canReadTodos.value) return;
  loading.value = true;
  try {
    const [allRes, pendingRes, completedRes] = await Promise.all([
      todoService.listMine({ page: 1, pageSize: 5 }),
      todoService.listMine({ completada: false, page: 1, pageSize: 20 }),
      todoService.listMine({ completada: true, page: 1, pageSize: 1 }),
    ]);

    allRecent.value = allRes.items;
    totalCount.value = allRes.totalCount;
    pendingTodos.value = pendingRes.items;
    pendingCount.value = pendingRes.totalCount;
    completedCount.value = completedRes.totalCount;
    authStore.pendingTodosCount = pendingRes.totalCount;
  } catch (error) {
    $q.notify({
      type: 'negative',
      message: parseApiError(error, 'Error al cargar los datos del dashboard.').message,
    });
  } finally {
    loading.value = false;
  }
}

async function markCompleted(item: TodoItem): Promise<void> {
  try {
    await todoService.toggleStatus(item.id);
    $q.notify({
      type: 'positive',
      message: `Tarea "${item.titulo}" marcada como completada.`,
    });
    await loadDashboardData();
  } catch (error) {
    $q.notify({
      type: 'negative',
      message: parseApiError(error, 'No se pudo actualizar la tarea.').message,
    });
  }
}

function confirmDelete(item: TodoItem): void {
  $q.dialog({
    title: 'Eliminar tarea',
    message: `¿Deseas eliminar permanentemente "${item.titulo}"?`,
    cancel: { label: 'Cancelar', flat: true, noCaps: true },
    ok: { label: 'Eliminar', color: 'primary', unelevated: true, noCaps: true },
    persistent: true,
  }).onOk(async () => {
    try {
      await todoService.remove(item.id);
      $q.notify({ type: 'info', message: 'Tarea eliminada.' });
      await loadDashboardData();
    } catch (error) {
      $q.notify({
        type: 'negative',
        message: parseApiError(error, 'No se pudo eliminar la tarea.').message,
      });
    }
  });
}

onMounted(() => {
  void loadDashboardData();
});
</script>

<style scoped lang="scss">
.hero-score {
  font-size: 3.1rem;
  font-weight: 800;
  line-height: 1;
  letter-spacing: -0.03em;
}

.donut-container {
  position: relative;
  width: 136px;
  height: 136px;
}

.donut-center {
  position: absolute;
}

.metric-dot {
  width: 9px;
  height: 9px;
  border-radius: 50%;
  display: inline-block;
}

.quick-icon-box {
  width: 48px;
  height: 48px;
  border-radius: 14px;
  background: var(--ts-input-bg);
  flex-shrink: 0;
}

.pending-item-card {
  background: #fafbfd;
  border: 1px solid var(--ts-border);
  border-radius: 14px;
  transition: border-color 0.15s ease, background 0.15s ease;

  &:hover {
    background: #ffffff;
    border-color: rgba(227, 6, 19, 0.25);
  }
}
</style>
