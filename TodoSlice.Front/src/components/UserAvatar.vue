<template>
  <div class="avatar-ring-wrapper" :style="wrapperStyle">
    <svg
      v-if="showRing"
      class="avatar-ring-svg"
      :width="outerSize"
      :height="outerSize"
      viewBox="0 0 100 100"
    >
      <!-- Arco Cyan -->
      <circle
        cx="50"
        cy="50"
        r="45"
        fill="none"
        stroke="#00B4D8"
        stroke-width="6"
        stroke-linecap="round"
        stroke-dasharray="68 215"
        stroke-dashoffset="0"
        transform="rotate(-145 50 50)"
      />
      <!-- Arco Amarillo -->
      <circle
        cx="50"
        cy="50"
        r="45"
        fill="none"
        stroke="#F5B700"
        stroke-width="6"
        stroke-linecap="round"
        stroke-dasharray="56 227"
        stroke-dashoffset="-76"
        transform="rotate(-145 50 50)"
      />
      <!-- Arco Rojo -->
      <circle
        cx="50"
        cy="50"
        r="45"
        fill="none"
        stroke="#E30613"
        stroke-width="6"
        stroke-linecap="round"
        stroke-dasharray="76 207"
        stroke-dashoffset="-140"
        transform="rotate(-145 50 50)"
      />
      <!-- Arco Púrpura -->
      <circle
        cx="50"
        cy="50"
        r="45"
        fill="none"
        stroke="#8B2FC9"
        stroke-width="6"
        stroke-linecap="round"
        stroke-dasharray="48 235"
        stroke-dashoffset="-224"
        transform="rotate(-145 50 50)"
      />
    </svg>
    <q-avatar
      :size="`${size}px`"
      :style="{ backgroundColor: bgColor }"
      text-color="white"
      class="text-weight-bold shadow-1"
    >
      <span :style="{ fontSize: `${Math.round(size * 0.36)}px` }">{{ initials }}</span>
    </q-avatar>
  </div>
</template>

<script setup lang="ts">
import { computed } from 'vue';
import { getAvatarColor, getInitials } from '@/utils/formatters';

interface Props {
  name: string | null | undefined;
  size?: number;
  showRing?: boolean;
}

const props = withDefaults(defineProps<Props>(), {
  size: 40,
  showRing: false,
});

const initials = computed(() => getInitials(props.name));
const bgColor = computed(() => getAvatarColor(props.name));
const outerSize = computed(() => (props.showRing ? props.size + 16 : props.size));

const wrapperStyle = computed(() => ({
  width: `${outerSize.value}px`,
  height: `${outerSize.value}px`,
}));
</script>

<style scoped lang="scss">
.avatar-ring-wrapper {
  position: relative;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  flex-shrink: 0;
}

.avatar-ring-svg {
  position: absolute;
  inset: 0;
  pointer-events: none;
}
</style>
