<template>
  <q-page class="flex flex-center q-pa-lg">
    <div class="ts-card q-pa-xl text-center" style="max-width: 460px">
      <q-avatar size="72px" color="red-1" text-color="primary" class="q-mb-md">
        <q-icon name="gpp_bad" size="38px" />
      </q-avatar>
      <div class="text-h5 ts-title q-mb-sm">Acceso Denegado</div>
      <div class="text-body2 ts-muted q-mb-lg">
        No cuentas con los permisos necesarios para acceder a esta sección. Si consideras que es un
        error, solicita a un administrador que actualice tu rol.
      </div>
      <q-btn
        color="primary"
        unelevated
        no-caps
        label="Volver al Dashboard"
        icon="arrow_back"
        style="border-radius: 12px"
        :to="{ name: 'dashboard' }"
      />
    </div>
  </q-page>
</template>

<script setup lang="ts"></script>
