<script setup lang="ts">
import type { IconName } from '../icons'
import Icon from './Icon.vue'

defineProps<{ icon?: IconName; title?: string; size?: number; filled?: boolean }>()
</script>

<template>
  <button type="button" :class="$slots.default ? 'btn' : 'icon'" :title="title"
          :aria-label="$slots.default ? undefined : title">
    <Icon v-if="icon" :name="icon" :size="size ?? ($slots.default ? 17 : 18)" :filled="filled" />
    <slot />
  </button>
</template>
