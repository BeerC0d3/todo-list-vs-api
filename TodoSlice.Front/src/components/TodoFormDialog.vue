<template>
  <q-dialog :model-value="modelValue" @update:model-value="$emit('update:modelValue', $event)">
    <q-card class="ts-card q-pa-sm" style="width: 480px; max-width: 94vw">
      <q-card-section class="row items-center justify-between q-pb-sm">
        <div class="text-h6 ts-title">
          {{ isEdit ? 'Editar Tarea' : 'Nueva Tarea' }}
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
            <div class="text-caption text-weight-medium q-mb-xs">Título *</div>
            <q-input
              v-model="form.titulo"
              outlined
              dense
              autofocus
              placeholder="Ej. Documentar arquitectura vertical slice"
              class="ts-form-input"
              counter
              maxlength="150"
              :rules="[
                (v) => !!v?.trim() || 'El título de la tarea es obligatorio.',
                (v) => v.trim().length <= 150 || 'El título no puede superar los 150 caracteres.',
              ]"
            />
          </div>

          <div>
            <div class="text-caption text-weight-medium q-mb-xs">Descripción (opcional)</div>
            <q-input
              v-model="form.descripcion"
              outlined
              dense
              type="textarea"
              rows="3"
              placeholder="Agrega detalles o pasos para esta tarea..."
              class="ts-form-input"
              counter
              maxlength="500"
              :rules="[
                (v) => !v || v.length <= 500 || 'La descripción no puede superar los 500 caracteres.',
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
              :label="isEdit ? 'Guardar cambios' : 'Crear tarea'"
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
import { todoService } from '@/services/todoService';
import type { TodoItem } from '@/types/api';
import { parseApiError } from '@/utils/errorHandler';

interface Props {
  modelValue: boolean;
  todo?: TodoItem | null;
}

const props = withDefaults(defineProps<Props>(), {
  todo: null,
});

const emit = defineEmits<{
  (e: 'update:modelValue', value: boolean): void;
  (e: 'saved'): void;
}>();

const $q = useQuasar();

const form = reactive({
  titulo: '',
  descripcion: '',
});

const saving = ref(false);
const errorMessage = ref('');

const isEdit = computed(() => Boolean(props.todo?.id));

watch(
  () => [props.modelValue, props.todo],
  () => {
    if (props.modelValue) {
      errorMessage.value = '';
      form.titulo = props.todo?.titulo ?? '';
      form.descripcion = props.todo?.descripcion ?? '';
    }
  },
  { immediate: true },
);

async function onSubmit(): Promise<void> {
  saving.value = true;
  errorMessage.value = '';
  try {
    const payload = {
      titulo: form.titulo.trim(),
      descripcion: form.descripcion.trim() ? form.descripcion.trim() : null,
    };

    if (props.todo) {
      await todoService.update(props.todo.id, payload);
      $q.notify({ type: 'positive', message: 'Tarea actualizada correctamente.' });
    } else {
      await todoService.create(payload);
      $q.notify({ type: 'positive', message: 'Tarea creada correctamente.' });
    }

    emit('update:modelValue', false);
    emit('saved');
  } catch (error) {
    errorMessage.value = parseApiError(error, 'No se pudo guardar la tarea.').message;
  } finally {
    saving.value = false;
  }
}
</script>
